# Revisão dos seis trechos de áudio

Os trechos abaixo estavam marcados como inaudíveis na primeira versão. Foram reextraídos de janelas maiores, reconhecidos localmente com Whisper Base e Small, e comparados com faster-whisper medium.en. Quando disponível, a faixa francesa/alemã do próprio BK2 serviu como evidência independente para o sentido. Nenhum áudio foi enviado a serviço externo.

| Cena e timecode final | PT-BR | Evidência | Confiança |
|---|---|---|---|
| `BKArenaFight` 00:00:18,040–00:00:37,340 | `... e rastejei para fora das chamas do tormento para mudar meu destino. Como recompensa pelos meus esforços, as Irmãs lançaram sua luz sobre mim e me entregaram o próprio alvo da minha vingança: Kratos, o servo de Ares!` | Whisper Small e medium.en recuperam a fala principal; as faixas francesa e alemã corroboram a referência a Kratos e ao servo de Ares. O começo audível é um fragmento de uma frase que já havia começado. | Alta, com fragmento inicial incompleto |
| `BKArenaFight` 00:00:38,620–00:00:44,540 (cue seguinte, alinhado ao contexto) | `Você se lembra daquele dia, espartano? Nunca me esquecerei daquele dia.` | Whisper medium.en localiza a pergunta em 00:00:38,620–00:00:41,260 e a resposta em 00:00:41,560–00:00:44,260. | Alta |
| `DeathKratos` 00:00:11,170–00:00:17,270 (cues 3–4) | `A escolha dos deuses é tão inútil... ...quanto os próprios deuses.` | Inglês e francês concordam com a frase completa; ela foi dividida entre os dois cues já existentes. | Alta |
| `DeathKratos` 00:00:31,170–00:00:37,440 | `Você jamais governará o Olimpo.` | Whisper Base e Small e a faixa francesa concordam no sentido. | Alta |
| `DeathKratos` 00:01:20,840–00:01:25,440 | `Mas havia muito mais pesando sobre os ombros de Kratos do que ele imaginava.` | O ASR inglês tropeça na expressão idiomática; a faixa francesa confirma a ideia de que Kratos ainda tinha um caminho pela frente. | Alta no sentido |
| `DeathKratos` 00:01:52,680–00:01:58,300 | `Ares! Destrua meus inimigos, e minha vida será sua!` | Whisper Small, faixa francesa e duas janelas mais amplas recuperam a fala; o cue anterior foi encurtado para terminar antes deste trecho. | Alta |
| `DeathKratos` 00:02:55,820–00:03:00,700 | `Sou a Titã Gaia, a mãe da Terra, sempre presente.` | Whisper Base e Small e a faixa francesa concordam na identificação de Gaia e no sentido. | Alta |

Os timecodes foram alinhados às palavras reconhecidas e mantidos sem sobreposição com os cues adjacentes. O Whisper medium.en divergiu dos modelos menores numa palavra da frase sobre a recompensa; por isso a versão PT-BR segue o sentido corroborado pelas faixas francesa e alemã. A confiança alta não significa transcrição oficial; ruído, música e início cortado ainda limitam o primeiro fragmento de `BKArenaFight`.
