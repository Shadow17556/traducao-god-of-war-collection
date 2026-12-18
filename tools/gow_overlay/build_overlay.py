#!/usr/bin/env python3
"""Compila o overlay Windows e embute os SRTs PT-BR no executável."""
from __future__ import annotations

import os
import subprocess
import tempfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).with_name("GowOverlay.cs")
OUTPUT = ROOT / "dist" / "God of War Collection Legendas.exe"
CSC_CANDIDATES = [
    Path(os.environ.get("CSC", r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe")),
    Path(r"C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"),
]


def main() -> None:
    csc = next((path for path in CSC_CANDIDATES if path.is_file()), None)
    if csc is None:
        raise SystemExit("Não encontrei o compilador do .NET Framework (csc.exe).")
    inputs = sorted((ROOT / "pt-BR").glob("gow*/*.srt"))
    if not inputs:
        raise SystemExit("Não encontrei SRTs em pt-BR/gow1 e pt-BR/gow2.")

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="gow_legendas_build_") as temp:
        bundle = Path(temp) / "subtitles.zip"
        with zipfile.ZipFile(bundle, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
            for source in inputs:
                archive.write(source, source.relative_to(ROOT / "pt-BR").as_posix())

        command = [
            str(csc), "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
            "/out:" + str(OUTPUT),
            "/reference:System.Windows.Forms.dll", "/reference:System.Drawing.dll",
            "/reference:System.IO.Compression.dll", "/reference:System.IO.Compression.FileSystem.dll",
            "/resource:" + str(bundle) + ",GowLegendas.subtitles.zip",
            str(SOURCE),
        ]
        subprocess.run(command, check=True)

    print("SRTs embutidos:", len(inputs))
    print("Executável:", OUTPUT)
    print("Tamanho:", OUTPUT.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
