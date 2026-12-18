#!/usr/bin/env python3
"""Converte os SRTs PT-BR do projeto para ASS com estilo ajustável."""
from __future__ import annotations

import argparse
import re
from pathlib import Path

TIME = re.compile(r"(\d{2}):(\d{2}):(\d{2}),(\d{3})")


def ass_time(value: str) -> str:
    match = TIME.fullmatch(value.strip())
    if not match:
        raise ValueError(f"timecode SRT inválido: {value}")
    hours, minutes, seconds, millis = map(int, match.groups())
    return f"{hours}:{minutes:02d}:{seconds:02d}.{millis // 10:02d}"


def convert(source: Path, destination: Path, size: int) -> None:
    text = source.read_text(encoding="utf-8-sig")
    blocks = re.split(r"\r?\n\s*\r?\n", text.strip()) if text.strip() else []
    header = f"""[Script Info]
Title: {source.stem} - PT-BR
ScriptType: v4.00+
WrapStyle: 2
ScaledBorderAndShadow: yes
YCbCr Matrix: TV.709
PlayResX: 1920
PlayResY: 1080

[V4+ Styles]
Format: Name,Fontname,Fontsize,PrimaryColour,SecondaryColour,OutlineColour,BackColour,Bold,Italic,Underline,StrikeOut,ScaleX,ScaleY,Spacing,Angle,BorderStyle,Outline,Shadow,Alignment,MarginL,MarginR,MarginV,Encoding
Style: GodOfWar,Arial,{size},&H00FFFFFF,&H0000D7FF,&HCC080808,&H66000000,-1,0,0,0,100,100,0,0,1,3,1,2,100,100,62,1

[Events]
Format: Layer,Start,End,Style,Name,MarginL,MarginR,MarginV,Effect,Text
"""
    events = []
    for block in blocks:
        lines = block.splitlines()
        if len(lines) < 3 or "-->" not in lines[1]:
            raise ValueError(f"bloco SRT inválido em {source}: {block[:80]!r}")
        start, end = (part.strip() for part in lines[1].split("-->", 1))
        caption = r"\N".join(
            line.replace("\\", "\\\\").replace("{", "\\{").replace("}", "\\}")
            for line in lines[2:]
        ).strip()
        if caption:
            events.append(
                f"Dialogue: 0,{ass_time(start)},{ass_time(end)},GodOfWar,,0,0,0,,{caption}"
            )
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(header + "\n".join(events) + ("\n" if events else ""), encoding="utf-8")


def main() -> None:
    parser = argparse.ArgumentParser(description="Gera legendas ASS estilizadas a partir dos SRTs PT-BR.")
    parser.add_argument("--font-size", type=int, default=46, help="tamanho da fonte ASS (padrão: 46)")
    parser.add_argument("--input", type=Path, default=Path("pt-BR"), help="pasta com gow1/gow2")
    parser.add_argument("--output", type=Path, default=Path("pt-BR-ass"), help="pasta ASS de saída")
    args = parser.parse_args()
    if not 20 <= args.font_size <= 80:
        parser.error("--font-size deve ficar entre 20 e 80")
    sources = sorted(args.input.glob("gow*/*.srt"))
    for source in sources:
        relative = source.relative_to(args.input).with_suffix(".ass")
        convert(source, args.output / relative, args.font_size)
    print(f"{len(sources)} arquivos ASS gerados em {args.output} com fonte {args.font_size}.")


if __name__ == "__main__":
    main()
