"""Generate two additional original uniform textures for the shared UV layout."""
from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory
import sys

svg=Path(__file__).with_name('jersey.svg').read_text()
out=Path(sys.argv[1])
out.mkdir(exist_ok=True,parents=True)
first=svg.index('  <path',svg.index('<g id="digits"'))
last=svg.index(' </g>',first)
one='<path d="M9 13L25 0H42V80H54V95H7V80H23V21L9 29Z"/>'
digits={
    'Receiver':('BANKS','M-43 0H-13L-5 8V40L-12 47L-5 54V87L-13 95H-43L-51 87V54L-44 47L-51 40V8Z M-34 16V39H-22V16Z M-34 55V79H-22V55Z'),
    'Lineman':('REED','M-51 0H-5V16L-29 95H-49L-24 17H-51Z')
}
with TemporaryDirectory() as tmp:
    for role,(surname,path) in digits.items():
        art=svg[:first]+'<path fill-rule="evenodd" d="'+path+'"/>'+one+svg[last:]
        file=Path(tmp)/(role+'.svg')
        file.write_text(art.replace('HAYES',surname))
        run(['inkscape',str(file),'-w','2048','-o',str(out/(role+'.png'))],check=True)
