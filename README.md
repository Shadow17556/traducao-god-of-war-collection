# God of War Collection — legendas PT-BR

Legendas externas em português brasileiro para as cenas do port VitaRT de **God of War** e **God of War II**. Cada legenda usa o mesmo nome-base do vídeo `.bk2`.

## Arquivos

- `pt-BR/gow1/` e `pt-BR/gow2/`: arquivos SRT com timecodes alinhados às cenas.
- `pt-BR-ass/`: versão ASS estilizada, centralizada, branca com contorno e sombra para boa leitura.
- `tools/srt_to_ass.py`: gera novamente os ASS e permite ajustar o tamanho da fonte.
- `dist/God of War Collection Legendas.exe`: overlay para exibir as legendas por cima do jogo.

Para mudar o tamanho na versão ASS, execute na pasta do projeto:

```powershell
python tools/srt_to_ass.py --font-size 52
```

Aceita valores de 20 a 80; o padrão é 46.

## Usar o overlay

1. Abra `God of War Collection Legendas.exe`.
2. Selecione a pasta principal do jogo já instalado.
3. Clique em **Iniciar monitoramento automático** e deixe o app aberto enquanto joga.

O app monitora os arquivos `.bk2` usados pelo processo do jogo e mostra a legenda correspondente numa janela transparente por cima do jogo. O tamanho é ajustável no app e pelos atalhos `Ctrl+Alt+PageUp/PageDown`; `Sync (s)` adianta ou atrasa a legenda. O modo manual permite escolher uma cena e iniciar o relógio no começo dela caso a detecção automática não reconheça o vídeo. O overlay exige que o jogo esteja em primeiro plano e em modo janela sem bordas ou janela. Com o jogo em foco, `Ctrl+Alt+Home` inicia ou zera a cena manual selecionada e `Ctrl+Alt+End` para o modo manual.

O overlay não altera os arquivos do jogo e não instala o texto dentro do VitaRT. Por isso, o controle de tamanho fica no app/atalhos e não no menu **Options** do jogo. A detecção automática foi validada com um processo de jogo simulado que abriu um `.bk2`; a busca confirma o arquivo encontrado e repete a detecção se a cena mudar durante a consulta. Ainda precisa ser conferida durante uma cutscene real na instalação do seu amigo. Se não detectar, use o modo manual e ajuste o sincronismo.

Para recompilar o app no Windows, com o compilador C# do .NET Framework disponível, execute:

```powershell
python tools/gow_overlay/build_overlay.py
```

O pacote oficial de vídeos HD não está incluído nem é necessário para preparar estas legendas. Nenhum jogo, PKG, vídeo ou dado extraído do jogo acompanha este repositório.

## Revisão

Os timecodes e a sequência dos índices foram verificados nos 73 arquivos (617 cues). As seis falas que estavam marcadas como inaudíveis foram reprocessadas localmente com Whisper Base, Small e medium.en, em janelas maiores e com comparação das faixas de áudio disponíveis. Todas foram recuperadas; os timecodes dos trechos revistos também foram ajustados. O registro das transcrições e decisões está em `docs/revisao-seis-trechos.md`. Outros 36 vídeos não tiveram fala reconhecível e quatro não permitiram extração do áudio. O bônus de bastidores `BonusRoadtoE3.bk2` foi omitido.

Transcrições automáticas podem errar nomes e palavras em falas sobrepostas ou com música. O pacote não deve ser tratado como transcrição oficial; confira a cena antes de reportar falhas de sincronização ou conteúdo.
