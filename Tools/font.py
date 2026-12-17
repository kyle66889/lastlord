from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
import pathlib, sys
font=TTFont(sys.argv[1])
s=subset.Subsetter()
s.populate(text="".join(chr(i) for i in range(32,127))+"".join(p.read_text(encoding="utf8") for p in pathlib.Path("Assets").rglob("*.cs")))
s.subset(font)
instantiateVariableFont(font,{"wght":700},inplace=True)
font.save("Assets/Resources/Noto.ttf")

