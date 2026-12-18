from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
import pathlib, sys
# Common hanzi (GB2312 level 1, 3755 characters) so players can type a lord's name.
common="".join(bytes([a,b]).decode("gb2312") for a in range(0xB0,0xD8) for b in range(0xA1,0xFF) if not (a==0xD7 and b>0xF9))
font=TTFont(sys.argv[1])
s=subset.Subsetter()
s.populate(text="".join(chr(i) for i in range(32,127))+common+"".join(p.read_text(encoding="utf8") for p in pathlib.Path("Assets").rglob("*.cs")))
s.subset(font)
instantiateVariableFont(font,{"wght":700},inplace=True)
font.save("Assets/Resources/Noto.ttf")
