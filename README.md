# God of War Collection — legendas PT-BR

Legendas externas em português brasileiro para as cenas do port VitaRT de **God of War** e **God of War II**. Cada legenda usa o mesmo nome-base do vídeo `.bk2`.

## Arquivos

- `pt-BR/gow1/` e `pt-BR/gow2/`: arquivos SRT com timecodes alinhados às cenas.
- `pt-BR-ass/`: versão ASS estilizada, centralizada, branca com contorno e sombra para boa leitura.
- `tools/srt_to_ass.py`: gera novamente os ASS e permite ajustar o tamanho da fonte.

Para mudar o tamanho na versão ASS, execute na pasta do projeto:

```powershell
python tools/srt_to_ass.py --font-size 52
```

Aceita valores de 20 a 80; o padrão é 46. Isso muda os arquivos ASS externos. **Não cria um controle no menu do jogo.**

## Compatibilidade com o jogo

O executável VitaRT v0.2.0 instalado não carrega arquivos `.srt` ou `.ass` como legendas de vídeo. Portanto, este pacote ainda não exibe legendas nas cutscenes dentro do jogo. Um controle de tamanho em **Options** exigiria alteração e recompilação do runtime VitaRT, incluindo um renderizador de legendas e a ligação do controle do menu a esse renderizador. O código-fonte do runtime não está incluído na instalação local, então não adicionei um botão sem efeito.

O pacote oficial de vídeos HD não está incluído nem é necessário para preparar estas legendas. Nenhum jogo, PKG, vídeo ou dado extraído do jogo acompanha este repositório.

## Revisão

Os timecodes e a sequência dos índices foram verificados nos 73 arquivos (617 cues). As seis falas que estavam marcadas como inaudíveis foram reprocessadas localmente com Whisper Base, Small e medium.en, em janelas maiores e com comparação das faixas de áudio disponíveis. Todas foram recuperadas; os timecodes dos trechos revistos também foram ajustados. O registro das transcrições e decisões está em `docs/revisao-seis-trechos.md`. Outros 36 vídeos não tiveram fala reconhecível e quatro não permitiram extração do áudio. O bônus de bastidores `BonusRoadtoE3.bk2` foi omitido.

Transcrições automáticas podem errar nomes e palavras em falas sobrepostas ou com música. O pacote não deve ser tratado como transcrição oficial; confira a cena antes de reportar falhas de sincronização ou conteúdo.
