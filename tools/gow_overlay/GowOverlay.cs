using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace GowLegendas
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class SubtitleLine
    {
        public TimeSpan Start;
        public TimeSpan End;
        public string Text;
    }

    internal sealed class Movie
    {
        public string Path;
        public string Label;
        public List<SubtitleLine> Lines;
        public int ProcessId;
    }

    internal sealed class MovieScanner
    {
        private readonly Dictionary<string, List<SubtitleLine>> captions;
        private readonly int ownPid = Process.GetCurrentProcess().Id;
        private readonly string root;

        public MovieScanner(string gameRoot)
        {
            root = Path.GetFullPath(gameRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            captions = LoadCaptions();
        }

        public List<Movie> GetMovies()
        {
            string movieRoot = Path.Combine(root, "game", "PCSA00126", "exec", "_movies", "PSP2");
            var result = new List<Movie>();
            if (!Directory.Exists(movieRoot)) return result;

            foreach (string path in Directory.GetFiles(movieRoot, "*.bk2", SearchOption.AllDirectories))
            {
                string lower = path.ToLowerInvariant();
                string game = lower.Contains("\\gow1\\") ? "gow1" : (lower.Contains("\\gow2\\") ? "gow2" : null);
                if (game == null) continue;
                string key = game + "/" + Path.GetFileNameWithoutExtension(path).ToLowerInvariant() + ".srt";
                List<SubtitleLine> lines;
                captions.TryGetValue(key, out lines);
                result.Add(new Movie {
                    Path = path,
                    Label = (game == "gow1" ? "God of War I" : "God of War II") + "  |  " + Path.GetFileNameWithoutExtension(path),
                    Lines = lines
                });
            }
            return result.OrderBy(m => m.Label, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public Movie FindOpenMovie(List<Movie> movies, Movie current)
        {
            if (current != null)
            {
                int currentPid = RestartManager.ProcessIdsUsingFiles(new string[] { current.Path }).FirstOrDefault(IsGameProcess);
                if (currentPid != 0) { current.ProcessId = currentPid; return current; }
            }

            // Binary narrowing is only an optimization. A cutscene can change while
            // Restart Manager answers successive queries, so confirm the leaf and
            // retry from a fresh snapshot before reporting no detection.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                List<Movie> candidates = movies;
                if (PreferredGamePid(RestartManager.ProcessIdsUsingFiles(candidates.Select(m => m.Path).ToArray())) == 0) return null;
                while (candidates.Count > 1)
                {
                    int middle = candidates.Count / 2;
                    List<Movie> left = candidates.Take(middle).ToList();
                    if (PreferredGamePid(RestartManager.ProcessIdsUsingFiles(left.Select(m => m.Path).ToArray())) != 0)
                    {
                        candidates = left;
                    }
                    else candidates = candidates.Skip(middle).ToList();
                }
                Movie leaf = candidates[0];
                int exactPid = PreferredGamePid(RestartManager.ProcessIdsUsingFiles(new string[] { leaf.Path }));
                if (exactPid != 0) { leaf.ProcessId = exactPid; return leaf; }
            }
            return null;
        }

        private int PreferredGamePid(IEnumerable<int> pids)
        {
            int foregroundPid = 0;
            IntPtr foreground = GetForegroundWindow();
            if (foreground != IntPtr.Zero) GetWindowThreadProcessId(foreground, out foregroundPid);
            int first = 0;
            foreach (int pid in pids)
            {
                if (!IsGameProcess(pid)) continue;
                if (pid == foregroundPid) return pid;
                if (first == 0) first = pid;
            }
            return first;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int processId);

        public int FindGameProcessId()
        {
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (IsGameProcess(process.Id)) return process.Id;
                }
                catch { }
                finally { process.Dispose(); }
            }
            return 0;
        }

        private bool IsGameProcess(int pid)
        {
            if (pid == ownPid) return false;
            Process process = null;
            try
            {
                process = Process.GetProcessById(pid);
                if (!String.Equals(process.ProcessName, "God of War Collection", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(process.ProcessName, "vitart", StringComparison.OrdinalIgnoreCase)) return false;
                string image = process.MainModule.FileName;
                return image.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
            finally { if (process != null) process.Dispose(); }
        }

        private static Dictionary<string, List<SubtitleLine>> LoadCaptions()
        {
            var map = new Dictionary<string, List<SubtitleLine>>(StringComparer.OrdinalIgnoreCase);
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("GowLegendas.subtitles.zip"))
            {
                if (stream == null) throw new InvalidOperationException("O pacote de legendas não foi embutido no executável.");
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read, false))
                {
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        string key = entry.FullName.Replace('\\', '/').ToLowerInvariant();
                        if (!key.EndsWith(".srt", StringComparison.OrdinalIgnoreCase)) continue;
                        using (StreamReader reader = new StreamReader(entry.Open(), Encoding.UTF8, true))
                            map[key] = ParseSrt(reader.ReadToEnd());
                    }
                }
            }
            return map;
        }

        private static List<SubtitleLine> ParseSrt(string text)
        {
            var result = new List<SubtitleLine>();
            string[] blocks = Regex.Split(text.Trim(), "\\r?\\n\\s*\\r?\\n");
            foreach (string block in blocks)
            {
                string[] lines = Regex.Split(block.Trim(), "\\r?\\n");
                if (lines.Length < 3) continue;
                string[] times = lines[1].Split(new string[] { "-->" }, StringSplitOptions.None);
                if (times.Length != 2) continue;
                TimeSpan start, end;
                if (!TryTime(times[0], out start) || !TryTime(times[1], out end) || end <= start) continue;
                string caption = String.Join(Environment.NewLine, lines.Skip(2)).Trim();
                if (caption.Length > 0) result.Add(new SubtitleLine { Start = start, End = end, Text = caption });
            }
            return result;
        }

        private static bool TryTime(string source, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            Match m = Regex.Match(source.Trim(), "^(\\d{2}):(\\d{2}):(\\d{2}),(\\d{3})$");
            if (!m.Success) return false;
            int h = Int32.Parse(m.Groups[1].Value);
            int min = Int32.Parse(m.Groups[2].Value);
            int sec = Int32.Parse(m.Groups[3].Value);
            int ms = Int32.Parse(m.Groups[4].Value);
            time = new TimeSpan(0, h, min, sec, ms);
            return true;
        }
    }

    internal static class RestartManager
    {
        private const int ErrorMoreData = 234;

        [StructLayout(LayoutKind.Sequential)]
        private struct FileTime
        {
            public uint Low;
            public uint High;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct UniqueProcess
        {
            public int ProcessId;
            public FileTime StartTime;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessInfo
        {
            public UniqueProcess Process;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string AppName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string ServiceName;
            public int AppType;
            public uint AppStatus;
            public uint SessionId;
            [MarshalAs(UnmanagedType.Bool)] public bool Restartable;
        }

        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
        private static extern int RmStartSession(out uint sessionHandle, int sessionFlags, StringBuilder sessionKey);

        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
        private static extern int RmRegisterResources(uint sessionHandle, uint fileCount, string[] files,
            uint appCount, UniqueProcess[] apps, uint serviceCount, string[] services);

        [DllImport("rstrtmgr.dll")]
        private static extern int RmGetList(uint sessionHandle, out uint processInfoNeeded, ref uint processInfo,
            [In, Out] ProcessInfo[] affectedApps, out uint rebootReasons);

        [DllImport("rstrtmgr.dll")]
        private static extern int RmEndSession(uint sessionHandle);

        public static List<int> ProcessIdsUsingFiles(string[] files)
        {
            var ids = new List<int>();
            if (files == null || files.Length == 0) return ids;
            uint session;
            int status = RmStartSession(out session, 0, new StringBuilder(33));
            if (status != 0) return ids;
            try
            {
                status = RmRegisterResources(session, (uint)files.Length, files, 0, null, 0, null);
                if (status != 0) return ids;
                uint needed, count = 128, reasons;
                ProcessInfo[] apps = new ProcessInfo[count];
                status = RmGetList(session, out needed, ref count, apps, out reasons);
                if (status == ErrorMoreData)
                {
                    count = Math.Max(needed, 128);
                    apps = new ProcessInfo[count];
                    status = RmGetList(session, out needed, ref count, apps, out reasons);
                }
                if (status == 0)
                    for (int i = 0; i < count; i++) if (apps[i].Process.ProcessId > 0) ids.Add(apps[i].Process.ProcessId);
            }
            catch { }
            finally { RmEndSession(session); }
            return ids;
        }
    }

    internal sealed class OverlayForm : Form
    {
        private string caption = "";
        private int fontSize = 46;

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;
        }

        public void SetCaption(string text, int size)
        {
            if (caption == text && fontSize == size) return;
            caption = text ?? "";
            fontSize = size;
            Invalidate();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020 | 0x00000080 | 0x00080000 | 0x08000000;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (String.IsNullOrWhiteSpace(caption)) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Max(0.75f, Math.Min(1.65f, ClientSize.Height / 1080f));
            float em = fontSize * scale;
            float panelWidth = ClientSize.Width * 0.86f;
            float x = (ClientSize.Width - panelWidth) / 2f;
            float innerWidth = panelWidth - 48 * scale;
            float measuredHeight;
            using (Font measureFont = new Font("Arial", em, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat measureFormat = new StringFormat())
            {
                measureFormat.Alignment = StringAlignment.Center;
                measureFormat.LineAlignment = StringAlignment.Center;
                measureFormat.Trimming = StringTrimming.Word;
                measuredHeight = g.MeasureString(caption, measureFont, (int)innerWidth, measureFormat).Height;
            }
            float panelHeight = Math.Max(em * 1.8f, measuredHeight + 26 * scale);
            float y = ClientSize.Height - panelHeight - 48 * scale;
            RectangleF panel = new RectangleF(x, y, panelWidth, panelHeight);
            using (GraphicsPath bg = RoundedRect(panel, 16 * scale))
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(155, 8, 8, 12)))
            using (Pen accent = new Pen(Color.FromArgb(165, 213, 173, 93), 1.5f * scale))
            {
                g.FillPath(shade, bg);
                g.DrawPath(accent, bg);
            }
            RectangleF textBox = new RectangleF(x + 24 * scale, y + 8 * scale, panelWidth - 48 * scale, panelHeight - 16 * scale);
            using (FontFamily family = new FontFamily("Arial"))
            using (GraphicsPath textPath = new GraphicsPath())
            using (StringFormat format = new StringFormat())
            using (Pen outline = new Pen(Color.FromArgb(245, 0, 0, 0), 4.5f * scale))
            using (SolidBrush white = new SolidBrush(Color.FromArgb(255, 255, 255, 248)))
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.Word;
                textPath.AddString(caption, family, (int)FontStyle.Bold, em, textBox, format);
                outline.LineJoin = LineJoin.Round;
                g.DrawPath(outline, textPath);
                g.FillPath(white, textPath);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox rootBox = new TextBox();
        private readonly Button browse = new Button();
        private readonly Button monitor = new Button();
        private readonly Button manualStart = new Button();
        private readonly Button manualStop = new Button();
        private readonly ComboBox scenes = new ComboBox();
        private readonly NumericUpDown size = new NumericUpDown();
        private readonly NumericUpDown delay = new NumericUpDown();
        private readonly Label status = new Label();
        private readonly OverlayForm overlay = new OverlayForm();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private List<Movie> movies = new List<Movie>();
        private MovieScanner scanner;
        private Movie activeMovie;
        private bool manualMode;
        private readonly Stopwatch movieClock = new Stopwatch();
        private DateTime lastSeen = DateTime.MinValue;
        private int activePid;
        private DateTime nextProcessLookup = DateTime.MinValue;
        private int scanInProgress;
        private int monitorGeneration;
        private string configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GowLegendas", "settings.ini");
        private const int HotkeyUp = 201;
        private const int HotkeyDown = 202;
        private const int HotkeyManualStart = 203;
        private const int HotkeyManualStop = 204;

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        private static readonly IntPtr HwndTopmost = new IntPtr(-1);

        public MainForm()
        {
            Text = "God of War Collection — Legendas PT-BR";
            Width = 690; Height = 310; MinimumSize = new Size(690, 310); MaximumSize = new Size(690, 310);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadConfig();
            timer.Interval = 250;
            timer.Tick += delegate { TickMonitor(); };
            FormClosing += delegate { timer.Stop(); SaveConfig(); overlay.Close();
                UnregisterHotKey(Handle, HotkeyUp); UnregisterHotKey(Handle, HotkeyDown);
                UnregisterHotKey(Handle, HotkeyManualStart); UnregisterHotKey(Handle, HotkeyManualStop); };
        }

        private void BuildUi()
        {
            var pathLabel = new Label { Text = "Pasta do jogo instalado", Left = 16, Top = 18, Width = 210 };
            rootBox.SetBounds(16, 42, 530, 27);
            browse.Text = "Procurar…"; browse.SetBounds(554, 41, 112, 29); browse.Click += Browse_Click;
            monitor.Text = "Iniciar monitoramento automático"; monitor.SetBounds(16, 81, 300, 34); monitor.Click += Monitor_Click;
            var sizeLabel = new Label { Text = "Tamanho", Left = 338, Top = 85, Width = 65 };
            size.Minimum = 30; size.Maximum = 68; size.Value = 46; size.SetBounds(404, 82, 68, 30);
            size.ValueChanged += delegate { overlay.SetCaption(CurrentCaption(), (int)size.Value); SaveConfig(); };
            var px = new Label { Text = "px", Left = 478, Top = 87, Width = 24 };
            var delayLabel = new Label { Text = "Sync (s)", Left = 505, Top = 85, Width = 76 };
            delay.DecimalPlaces = 1; delay.Increment = 0.1m; delay.Minimum = -5; delay.Maximum = 5; delay.Value = 0;
            delay.SetBounds(582, 82, 84, 30); delay.ValueChanged += delegate { SaveConfig(); };
            var manualLabel = new Label { Text = "Cena manual (use se a detecção automática não reconhecer o vídeo)", Left = 16, Top = 128, Width = 520 };
            scenes.DropDownStyle = ComboBoxStyle.DropDownList; scenes.SetBounds(16, 151, 440, 28);
            manualStart.Text = "Iniciar / zerar"; manualStart.SetBounds(466, 150, 112, 30); manualStart.Click += ManualStart_Click;
            manualStop.Text = "Parar manual"; manualStop.SetBounds(584, 150, 82, 30); manualStop.Click += delegate { StopManual(); };
            status.SetBounds(16, 197, 650, 50); status.Text = "Escolha a pasta instalada e inicie. O overlay é exibido sobre o jogo em janela sem bordas.";
            var hotkeyLabel = new Label { Text = "Atalhos: Ctrl+Alt+PageUp/PageDown tamanho; Home inicia/zera cena manual; End para.", Left = 16, Top = 252, Width = 650 };
            Controls.AddRange(new Control[] { pathLabel, rootBox, browse, monitor, sizeLabel, size, px, delayLabel, delay,
                manualLabel, scenes, manualStart, manualStop, status, hotkeyLabel });
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RegisterHotKey(Handle, HotkeyUp, 0x0002 | 0x0001, 0x21); // Ctrl+Alt+PageUp
            RegisterHotKey(Handle, HotkeyDown, 0x0002 | 0x0001, 0x22); // Ctrl+Alt+PageDown
            RegisterHotKey(Handle, HotkeyManualStart, 0x0002 | 0x0001, 0x24); // Ctrl+Alt+Home
            RegisterHotKey(Handle, HotkeyManualStop, 0x0002 | 0x0001, 0x23); // Ctrl+Alt+End
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyUp && size.Value < size.Maximum) size.Value += 1;
                if (id == HotkeyDown && size.Value > size.Minimum) size.Value -= 1;
                if (id == HotkeyManualStart) ManualStart_Click(this, EventArgs.Empty);
                if (id == HotkeyManualStop) StopManual();
            }
            base.WndProc(ref m);
        }

        private void Browse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Selecione a pasta principal do God of War Collection";
                if (Directory.Exists(rootBox.Text)) dialog.SelectedPath = rootBox.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) rootBox.Text = dialog.SelectedPath;
            }
        }

        private void Monitor_Click(object sender, EventArgs e)
        {
            string root = rootBox.Text.Trim().Trim('"');
            string videoRoot = Path.Combine(root, "game", "PCSA00126", "exec", "_movies", "PSP2");
            if (!Directory.Exists(videoRoot))
            {
                MessageBox.Show(this, "Não achei game\\PCSA00126\\exec\\_movies\\PSP2 nessa pasta. Selecione a pasta principal do jogo.",
                    "Pasta do jogo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            scanner = new MovieScanner(root);
            movies = scanner.GetMovies();
            if (movies.Count == 0)
            {
                MessageBox.Show(this, "Não encontrei arquivos de cutscene .bk2 na instalação selecionada.", "Vídeos não encontrados",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            scenes.Items.Clear();
            foreach (Movie movie in movies) scenes.Items.Add(movie);
            scenes.DisplayMember = "Label";
            if (scenes.Items.Count > 0) scenes.SelectedIndex = 0;
            rootBox.Text = root;
            monitorGeneration++;
            activeMovie = null; activePid = 0; manualMode = false; movieClock.Reset();
            timer.Start();
            SaveConfig();
            status.Text = "Monitorando " + movies.Count + " cenas BK2. Abra o jogo; as legendas aparecem quando uma cena com falas for detectada.";
        }

        private void ManualStart_Click(object sender, EventArgs e)
        {
            Movie selected = scenes.SelectedItem as Movie;
            if (selected == null || scanner == null) { status.Text = "Inicie o monitoramento e selecione uma cena."; return; }
            monitorGeneration++;
            activeMovie = selected;
            manualMode = true;
            activePid = scanner.FindGameProcessId();
            movieClock.Restart();
            lastSeen = DateTime.Now;
            status.Text = "Legenda manual iniciada: " + selected.Label + ". A janela do jogo precisa estar em primeiro plano.";
        }

        private void StopManual()
        {
            if (!manualMode) return;
            monitorGeneration++;
            manualMode = false;
            activeMovie = null; activePid = 0; movieClock.Reset();
            overlay.Hide();
            status.Text = "Legenda manual parada.";
        }

        private void TickMonitor()
        {
            if (scanner == null) return;
            if (!manualMode && Interlocked.CompareExchange(ref scanInProgress, 1, 0) == 0)
            {
                MovieScanner scan = scanner;
                List<Movie> knownMovies = movies;
                Movie currentlyActive = activeMovie;
                int generation = monitorGeneration;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Movie found = null;
                    try { found = scan.FindOpenMovie(knownMovies, currentlyActive); } catch { }
                    if (IsDisposed || !IsHandleCreated) { Interlocked.Exchange(ref scanInProgress, 0); return; }
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            try { if (generation == monitorGeneration) ApplyScanResult(found); }
                            finally { Interlocked.Exchange(ref scanInProgress, 0); }
                        });
                    }
                    catch { Interlocked.Exchange(ref scanInProgress, 0); }
                });
            }

            UpdateOverlay();
        }

        private void ApplyScanResult(Movie found)
        {
            if (found != null)
            {
                manualMode = false;
                if (activeMovie == null || !String.Equals(activeMovie.Path, found.Path, StringComparison.OrdinalIgnoreCase) || activePid != found.ProcessId)
                {
                    activeMovie = found; activePid = found.ProcessId; movieClock.Restart();
                    status.Text = found.Lines == null ? "Cena detectada sem legenda: " + found.Label : "Cena detectada: " + found.Label;
                }
                lastSeen = DateTime.Now;
            }
            else if (!manualMode && activeMovie != null && DateTime.Now - lastSeen > TimeSpan.FromSeconds(1.2))
            {
                activeMovie = null; activePid = 0; movieClock.Reset();
            }
        }

        private void UpdateOverlay()
        {
            if (activePid == 0 && manualMode && DateTime.Now >= nextProcessLookup)
            {
                activePid = scanner.FindGameProcessId();
                nextProcessLookup = DateTime.Now.AddSeconds(1);
            }
            string text = CurrentCaption();
            IntPtr foreground = GetForegroundWindow();
            uint foregroundPid = 0;
            if (foreground != IntPtr.Zero) GetWindowThreadProcessId(foreground, out foregroundPid);
            bool gameForeground = activePid != 0 && foregroundPid == (uint)activePid;
            if (gameForeground && !String.IsNullOrWhiteSpace(text))
            {
                IntPtr gameWindow = foreground;
                RECT rect;
                if (GetWindowRect(gameWindow, out rect) && rect.Right > rect.Left && rect.Bottom > rect.Top)
                {
                    overlay.Bounds = new Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
                    overlay.SetCaption(text, (int)size.Value);
                    if (!overlay.Visible) overlay.Show();
                    SetWindowPos(overlay.Handle, HwndTopmost, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, 0x0010 | 0x0040);
                }
            }
            else if (overlay.Visible) overlay.Hide();
        }

        private string CurrentCaption()
        {
            if (activeMovie == null || activeMovie.Lines == null || !movieClock.IsRunning) return "";
            double elapsed = movieClock.Elapsed.TotalSeconds - (double)delay.Value;
            foreach (SubtitleLine line in activeMovie.Lines)
                if (elapsed >= line.Start.TotalSeconds && elapsed < line.End.TotalSeconds) return line.Text;
            return "";
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(configPath))
                {
                    string known = @"C:\Jogos\God of War Collection";
                    if (Directory.Exists(known)) rootBox.Text = known;
                    return;
                }
                foreach (string line in File.ReadAllLines(configPath))
                {
                    int eq = line.IndexOf('='); if (eq <= 0) continue;
                    string key = line.Substring(0, eq); string value = line.Substring(eq + 1);
                    if (key == "root") rootBox.Text = value;
                    if (key == "size") { decimal n; if (Decimal.TryParse(value, out n)) size.Value = Math.Max(size.Minimum, Math.Min(size.Maximum, n)); }
                    if (key == "delay") { decimal n; if (Decimal.TryParse(value, out n)) delay.Value = Math.Max(delay.Minimum, Math.Min(delay.Maximum, n)); }
                }
            }
            catch { }
        }

        private void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(configPath));
                File.WriteAllLines(configPath, new string[] { "root=" + rootBox.Text, "size=" + size.Value, "delay=" + delay.Value });
            }
            catch { }
        }
    }
}
