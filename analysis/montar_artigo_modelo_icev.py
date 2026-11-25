"""Monta o artigo no modelo iCEV (Modelo_Artigo_TCC_2025.2) a partir do .docx revisado pelo autor."""
import copy, re, shutil, zipfile, os
from xml.sax.saxutils import escape
import docx
from docx.text.paragraph import Paragraph
from lxml import etree

W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'
R = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships'
NSW = '{%s}' % W
SRC = 'usuario.docx'
TPL = 'tpl'          # modelo convertido e descompactado
OUT = 'out'

shutil.rmtree(OUT, ignore_errors=True)
shutil.copytree(TPL, OUT)

TNR = '<w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="Times New Roman" w:cs="Times New Roman"/>'

# --------------------------------------------------------------------------- números
NUM_RE = re.compile(r'(?<![\d,.])(\d{1,3})((?:[   ]\d{3})+)(?![\d])')
changed = []


def fix_numbers(s):
    def rep(m):
        out = m.group(1) + re.sub(r'[   ]', '.', m.group(2))
        changed.append((m.group(0), out))
        return out
    return NUM_RE.sub(rep, s)


# --------------------------------------------------------------------------- runs
def run(text, b=False, i=False, sz=24, sup=False, highlight=False):
    if text == '':
        return ''
    rpr = TNR + ('<w:b/><w:bCs/>' if b else '') + ('<w:i/><w:iCs/>' if i else '') + \
        ('<w:highlight w:val="yellow"/>' if highlight else '') + \
        f'<w:sz w:val="{sz}"/><w:szCs w:val="{sz}"/>' + ('<w:vertAlign w:val="superscript"/>' if sup else '')
    return f'<w:r><w:rPr>{rpr}</w:rPr><w:t xml:space="preserve">{escape(text)}</w:t></w:r>'


def runs_from(par, sz=24, force_b=None, force_i=None, upper=False):
    """Runs do parágrafo de origem, preservando negrito e itálico do autor."""
    out = []
    for r in par.runs:
        t = fix_numbers(r.text)
        for a_, b_ in RENUM:
            t = t.replace(a_, b_)
        if upper:
            t = t.upper()
        b = bool(r.bold) if force_b is None else force_b
        i = bool(r.italic) if force_i is None else force_i
        out.append(run(t, b, i, sz))
    return ''.join(out)


def p(content, jc='both', line=360, first=709, before=0, after=0, keep_next=False, ind_left=None, style=None, keep_lines=False):
    ppr = ''
    if style:
        ppr += f'<w:pStyle w:val="{style}"/>'
    if keep_next:
        ppr += '<w:keepNext/>'
    if keep_lines:
        ppr += '<w:keepLines/>'
    ppr += f'<w:spacing w:lineRule="auto" w:line="{line}" w:before="{before}" w:after="{after}"/>'
    ind = ''
    if first:
        ind += f' w:firstLine="{first}"'
    if ind_left is not None:
        ind += f' w:left="{ind_left}"'
    if ind:
        ppr += f'<w:ind{ind}/>'
    ppr += f'<w:jc w:val="{jc}"/>'
    return f'<w:p><w:pPr>{ppr}</w:pPr>{content}</w:p>'


def blank(line=360):
    return p('', line=line, first=0)


# --------------------------------------------------------------------------- fonte
src = docx.Document(SRC)
body_src = list(src.element.body.iterchildren())
paras = {}
items = []
for el in body_src:
    tag = el.tag.split('}')[1]
    if tag == 'p':
        items.append(('p', Paragraph(el, src)))
    elif tag == 'tbl':
        items.append(('t', el))


def find(prefix):
    for k, x in items:
        if k == 'p' and x.text.startswith(prefix):
            return x
    raise KeyError(prefix)


# --------------------------------------------------------------------------- imagens
src_zip = zipfile.ZipFile(SRC)
src_rels = etree.fromstring(src_zip.read('word/_rels/document.xml.rels'))
rel_target = {r.get('Id'): r.get('Target') for r in src_rels}
out_rels_path = os.path.join(OUT, 'word/_rels/document.xml.rels')
out_rels = etree.parse(out_rels_path)
img_counter = [0]


def copy_drawing(par_el):
    """Copia o <w:drawing> do parágrafo de origem para o modelo, com nova relação e mídia."""
    drawing = par_el.find('.//' + NSW + 'drawing')
    blip = drawing.find('.//{http://schemas.openxmlformats.org/drawingml/2006/main}blip')
    old = blip.get('{%s}embed' % R)
    target = rel_target[old]
    data = src_zip.read('word/' + target)
    img_counter[0] += 1
    name = f'artigo_fig{img_counter[0]}.png'
    os.makedirs(os.path.join(OUT, 'word/media'), exist_ok=True)
    open(os.path.join(OUT, 'word/media', name), 'wb').write(data)
    rid = f'rIdFig{img_counter[0]}'
    rel = etree.SubElement(out_rels.getroot(), '{http://schemas.openxmlformats.org/package/2006/relationships}Relationship')
    rel.set('Id', rid)
    rel.set('Type', 'http://schemas.openxmlformats.org/officeDocument/2006/relationships/image')
    rel.set('Target', 'media/' + name)
    blip.set('{%s}embed' % R, rid)
    # ids únicos para os objetos de desenho
    for dp in drawing.iter('{http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing}docPr'):
        dp.set('id', str(1000 + img_counter[0]))
    xml = etree.tostring(drawing).decode()
    return f'<w:r><w:rPr>{TNR}</w:rPr>{xml}</w:r>'


FIG = '/home/claude/TCC/docs/fase-6-experimentos/figuras/'


def new_image(path, width_cm):
    from PIL import Image as _I
    w, h = _I.open(path).size
    cx = int(width_cm * 360000)
    cy = int(cx * h / w)
    img_counter[0] += 1
    n = img_counter[0]
    name = f'artigo_fig{n}.png'
    shutil.copy(path, os.path.join(OUT, 'word/media', name))
    rid = f'rIdFig{n}'
    rel = etree.SubElement(out_rels.getroot(), '{http://schemas.openxmlformats.org/package/2006/relationships}Relationship')
    rel.set('Id', rid)
    rel.set('Type', 'http://schemas.openxmlformats.org/officeDocument/2006/relationships/image')
    rel.set('Target', 'media/' + name)
    return ('<w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0" '
            'xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing">'
            f'<wp:extent cx="{cx}" cy="{cy}"/><wp:docPr id="{1000 + n}" name="Figura {n}"/>'
            '<a:graphic xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main">'
            '<a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture">'
            '<pic:pic xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture">'
            f'<pic:nvPicPr><pic:cNvPr id="{1000 + n}" name="{name}"/><pic:cNvPicPr/></pic:nvPicPr>'
            f'<pic:blipFill><a:blip xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" r:embed="{rid}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>'
            f'<pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{cx}" cy="{cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr>'
            '</pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>')


def figure_block(num, title_parts, path, width_cm, fonte):
    t = run(f'Figura {num} — ', b=True) + ''.join(run(x, b=True, i=it) for x, it in title_parts)
    return (p(t, jc='left', line=240, first=0, before=240, after=120, keep_next=True) +
            p(new_image(path, width_cm), jc='center', line=240, first=0, before=60, after=60, keep_next=True) +
            p(run(fix_numbers(fonte), sz=20), jc='left', line=240, first=0, before=60, after=240))


# acréscimos ao fim de parágrafos do autor (prefixo -> texto)
APPEND = {
    'A analogia com o Sudoku ajuda': ' A Figura 1 ilustra a analogia: em (a), a casa com menos opções recebe o número 2 e, pelas regras de linha, coluna e bloco, três casas relacionadas ficam com o 3 como única opção; em (b), o mesmo acontece com terrenos: a célula colapsada em água retira a montanha das opções das quatro vizinhas.',
    'Em problemas com restrições': ' A Figura 2 resume o esquema: cada população gera filhos dentro de si, e a avaliação de cada filho decide para qual delas ele vai; no espaço de busca, os infactíveis se aproximam da fronteira em que a soma de violações é zero, enquanto os factíveis sobem em qualidade.',
    'O tileset tem dez módulos': ' A Figura 3 mostra o efeito desses ajustes em mapas factíveis obtidos em pilotos do FI-2Pop-WFC: antes deles, o mapa válido era uma mistura aleatória de terrenos; depois, florestas e campos formam manchas e a montanha aparece cercada de colinas.',
    'A restrição de presença e os detalhes': ' A Figura 4 mostra quatro desses atalhos, todos considerados factíveis pelas regras vigentes em cada piloto.',
    'O FI-2Pop-WFC terminou mais perto': ' A Figura 5 mostra essa separação: no 32×32, todos os valores do G3 ficam abaixo de todos os do G2, e estes abaixo de todos os do G1; no 64×64, a ordem se mantém, embora o G3 não chegue a zero.',
    'No 32×32, das 13 execuções': ' A Figura 6 mostra como essa diferença se forma ao longo da busca: o G2 estaciona perto de 0,65 nas primeiras dezenas de milhares de gerações, porque sortear mais mapas quase não melhora o melhor encontrado, enquanto o G3 acumula progresso até a factibilidade.',
    'Depois do primeiro factível': ' A Figura 7 mostra essa dinâmica: a população infactível permanece perto do limite de 60 indivíduos; a factível surge em momentos diferentes em cada semente e se estabiliza entre 10 e 15 indivíduos; e quase todas as migrações ocorrem no sentido factível → infactível.',
    'Para isolar o efeito das duas populações': ' Na Figura 6, a curva mediana do GA1 fica praticamente sobreposta à do G3 durante toda a busca.',
}
# figuras inseridas depois de um parágrafo (prefixo) ou depois da "Fonte" de uma tabela
AFTER_PAR = {
    'A analogia com o Sudoku ajuda': (1, [('Analogia entre o Sudoku e o colapso do WFC', False)], FIG + 'conceito_wfc_sudoku.png', 14.5, 'Fonte: elaborada pelo autor.'),
    'Em problemas com restrições': (2, [('Esquema do FI-2Pop e seu efeito no espaço de busca', False)], FIG + 'conceito_fi2pop.png', 16, 'Fonte: elaborada pelo autor, com base em Kimbrough et al. (2008).'),
    'A restrição de presença e os detalhes': (4, [('Atalhos encontrados pelo GA nas primeiras versões das restrições (32×32, pilotos)', False)], FIG + 'specification_gaming.png', 16, 'Fonte: dados da pesquisa. Mapas da versão inicial do tileset, anteriores às regras de presença e de forma do rio.'),
    'No 32×32, das 13 execuções': (6, [('Melhor soma de violações por geração no 32×32 (mediana e quartis, 30 sementes)', False)], FIG + 'curvas_32_g2_ga1_g3.png', 15.5, 'Fonte: dados da pesquisa. GA1: controle com uma população (Seção 4.6).'),
    'Depois do primeiro factível': (7, [('Dinâmica populacional do FI-2Pop-WFC no 32×32 (30 sementes)', False)], FIG + 'dinamica_g3_32.png', 12, 'Fonte: dados da pesquisa. Linhas finas: uma execução; linhas grossas: mediana entre as execuções (a mediana da população factível só sai de zero quando mais da metade das execuções já encontrou um factível).'),
}
AFTER_TABLE = {
    'Tabela 1': (3, [('Mapas factíveis antes e depois dos ajustes de coerência (32×32, pilotos)', False)], '/home/claude/TCC/docs/fase-5b-coerencia/figuras/g3_32_etapa1_mapas.png', 16, 'Fonte: dados da pesquisa. Esquerda e centro: versão final (sementes de piloto 4 000 005 e 4 000 001); direita: versão inicial (semente 4 000 002).'),
    'Tabela 4': (5, [('Soma de violações do mapa entregue por grupo (30 sementes por grupo)', False)], FIG + 'box_soma_violacoes.png', 15.5, 'Fonte: dados da pesquisa. Cada ponto é uma execução; 0 = mapa factível.'),
}
RENUM = [('Figura 1 — Melhor', 'Figura 8 — Melhor'), ('Figura 2 — Evolução', 'Figura 9 — Evolução'),
         ('Figura 3 — Evolução', 'Figura 10 — Evolução'), ('Figura 4 — Melhor', 'Figura 11 — Melhor'),
         ('A Figura 1 mostra', 'A Figura 8 mostra'), ('As Figuras 2 e 3', 'As Figuras 9 e 10'), ('A Figura 4 mostra', 'A Figura 11 mostra'),
         ('ainda descia ao fim do orçamento.', 'ainda descia ao fim do orçamento (Figura 11).')]

# --------------------------------------------------------------------------- tabelas
def table_xml(tbl_el, first_col_bold=False):
    tbl = docx.table.Table(tbl_el, src)
    rows = tbl.rows
    ncol = len(tbl.columns)
    total = 9071  # largura útil em dxa (16 cm)
    # largura proporcional ao maior texto de cada coluna (mín. 1.300)
    lens = [max(len(r.cells[c].text) for r in rows) for c in range(ncol)]
    s = sum(lens)
    minw = [max(1300, 115 * max(len(w) for r in rows for w in (r.cells[c].text.split() or [''])) + 200) for c in range(ncol)]
    widths = [max(minw[c], int(total * lens[c] / s)) for c in range(ncol)]
    k = total / sum(widths)
    widths = [int(w * k) for w in widths]
    widths[-1] += total - sum(widths)
    grid = ''.join(f'<w:gridCol w:w="{w}"/>' for w in widths)
    out = [f'<w:tbl><w:tblPr><w:tblW w:w="{total}" w:type="dxa"/><w:jc w:val="center"/>'
           '<w:tblBorders><w:top w:val="single" w:sz="8" w:space="0" w:color="000000"/>'
           '<w:bottom w:val="single" w:sz="8" w:space="0" w:color="000000"/></w:tblBorders>'
           '<w:tblLayout w:type="fixed"/><w:tblCellMar><w:left w:w="80" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tblCellMar>'
           f'<w:tblLook w:val="04A0"/></w:tblPr><w:tblGrid>{grid}</w:tblGrid>']
    for ri, row in enumerate(rows):
        hdr = ri == 0
        trpr = '<w:trPr><w:tblHeader/><w:cantSplit/></w:trPr>' if hdr else '<w:trPr><w:cantSplit/></w:trPr>'
        cells = []
        for ci, cell in enumerate(row.cells):
            borders = '<w:tcBorders><w:bottom w:val="single" w:sz="6" w:space="0" w:color="000000"/></w:tcBorders>' if hdr else ''
            content = ''
            long_col = max(len(r.cells[ci].text) for r in rows) > 30
            for cp in cell.paragraphs:
                rr = ''.join(run(fix_numbers(r.text), True if hdr else bool(r.bold), bool(r.italic), 20) for r in cp.runs)
                content += p(rr, jc='left' if (ci == 0 or long_col) else 'center', line=240, first=0, before=20, after=20, keep_next=True)
            cells.append(f'<w:tc><w:tcPr><w:tcW w:w="{widths[ci]}" w:type="dxa"/>{borders}<w:vAlign w:val="center"/></w:tcPr>{content}</w:tc>')
        out.append(f'<w:tr>{trpr}{"".join(cells)}</w:tr>')
    out.append('</w:tbl>')
    return ''.join(out)


# --------------------------------------------------------------------------- cabeçalho do artigo
B = []
B.append(p(run('FI-2Pop-WFC:', b=True), jc='center', line=360, first=0))
B.append(p(run('geração de mapas coerentes com ') + run('Wave Function Collapse', i=True) +
           run(' guiado por algoritmo genético de duas populações'), jc='center', line=360, first=0))
B.append(blank())
fn = '<w:r><w:rPr><w:rStyle w:val="FootnoteReference"/>' + TNR + '<w:b/><w:sz w:val="24"/><w:szCs w:val="24"/><w:vertAlign w:val="superscript"/></w:rPr><w:footnoteReference w:id="{}"/></w:r>'
B.append(p(run('Nícolas Leão', b=True) + fn.format(2), jc='right', line=240, first=0))
B.append(p(run('Samuel Vinícius', b=True) + fn.format(3), jc='right', line=240, first=0))
B.append(blank())

# Resumo
B.append(p(run('Resumo:', b=True), line=240, first=0, after=120))
B.append(p(runs_from(find('O Wave Function Collapse (WFC) gera')), line=240, first=0))
B.append(blank(240))
B.append(p(run('Palavras-chave: ', b=True) +
           run('Wave Function Collapse; algoritmos genéticos; geração procedural de conteúdo.', i=True), line=240, first=0))
B.append(blank(240))
B.append(p(run('Abstract:', b=True), line=240, first=0, after=120))
B.append(p(runs_from(find('Wave Function Collapse (WFC) generates')), line=240, first=0))
B.append(blank(240))
B.append(p(run('Keywords: ', b=True) +
           run('Wave Function Collapse; genetic algorithms; procedural content generation.', i=True), line=240, first=0))
B.append(blank(240))

# --------------------------------------------------------------------------- corpo
start = next(i for i, (k, x) in enumerate(items) if k == 'p' and x.text == '1 Introdução')
roman = ['i', 'ii', 'iii', 'iv', 'v', 'vi']
list_i = 0
in_refs = False
pending_caption = None
last_caption = ''
k_i = start
while k_i < len(items):
    kind, x = items[k_i]
    k_i += 1
    if kind == 't':
        B.append(table_xml(x))
        continue
    el = x._element
    style = x.style.name
    text = x.text
    if style == 'Heading 2':
        t = text.strip()
        if t == 'Referências':
            in_refs = True
            B.append(p(run('REFERÊNCIAS', b=True), jc='left', line=360, first=0, before=240, after=240, keep_next=True))
            continue
        if t == '6 Conclusão':
            t = '6 Considerações finais'
        B.append(p(run(t.upper(), sz=28), jc='left', line=360, first=0, before=360, after=160, keep_next=True))
        continue
    if style == 'Heading 3':
        B.append(p(runs_from(x, force_b=True), jc='left', line=360, first=0, before=240, after=120, keep_next=True))
        continue
    if in_refs:
        B.append(p(runs_from(x), jc='left', line=240, first=0, after=240))
        continue
    if el.findall('.//' + NSW + 'drawing'):
        B.append(p(copy_drawing(el), jc='center', line=240, first=0, before=60, after=60, keep_next=True))
        continue
    if el.find('.//' + NSW + 'numPr') is not None:
        B.append(p(run(f'({roman[list_i]}) ') + runs_from(x), line=360, first=709))
        list_i += 1
        continue
    if text.startswith(('Tabela ', 'Figura ')):
        last_caption = text.split(' —')[0]
        B.append(p(runs_from(x), jc='left', line=240, first=0, before=240, after=120, keep_next=True))
        continue
    if text.startswith('Fonte:'):
        B.append(p(runs_from(x, sz=20), jc='left', line=240, first=0, before=60, after=240))
        if last_caption in AFTER_TABLE:
            B.append(figure_block(*AFTER_TABLE.pop(last_caption)))
        continue
    if text.strip() == '':
        continue
    extra = ''
    key = next((k for k in APPEND if text.startswith(k)), None)
    if key:
        extra = run(APPEND[key])
    B.append(p(runs_from(x) + extra))
    key2 = next((k for k in AFTER_PAR if text.startswith(k)), None)
    if key2:
        B.append(figure_block(*AFTER_PAR.pop(key2)))

body_xml = ''.join(B)

# --------------------------------------------------------------------------- document.xml
doc_path = os.path.join(OUT, 'word/document.xml')
doc = open(doc_path, encoding='utf-8').read()
m_body = re.search(r'<w:body>(.*)(<w:sectPr.*</w:sectPr>)</w:body>', doc, re.S)
sect = m_body.group(2)
# margens do modelo: superior e esquerda 3 cm; inferior e direita 2 cm
sect = re.sub(r'<w:pgMar [^>]*/>', '<w:pgMar w:left="1701" w:right="1134" w:gutter="0" w:header="1365" w:top="1701" w:footer="454" w:bottom="1134"/>', sect)
doc = doc[:m_body.start(1)] + body_xml + sect + doc[m_body.end(2):]
open(doc_path, 'w', encoding='utf-8').write(doc)
out_rels.write(out_rels_path, xml_declaration=True, encoding='UTF-8', standalone=True)

# --------------------------------------------------------------------------- notas de rodapé
fpath = os.path.join(OUT, 'word/footnotes.xml')
f = open(fpath, encoding='utf-8').read()


def foot(text_runs):
    return text_runs


aluno = ('Graduando em ', '[curso]', ' pelo Instituto de Ensino Superior iCEV - PI. E-mail: ', '[e-mail]', '.')
prof = ('', '[Titulação]', ' em ', '[área]', ' pelo ', '[instituição]', '. Professor orientador no Instituto de Ensino Superior iCEV. E-mail: ', '[e-mail]', '.')


def fruns(parts):
    o = ''
    for s in parts:
        hl = s.startswith('[')
        o += ('<w:r><w:rPr>' + TNR + ('<w:highlight w:val="yellow"/>' if hl else '') +
              f'<w:sz w:val="20"/><w:szCs w:val="20"/></w:rPr><w:t xml:space="preserve">{escape(s)}</w:t></w:r>') if s else ''
    return o


def replace_note(xml, nid, parts):
    pat = re.compile(r'(<w:footnote w:id="%d">.*?<w:footnoteRef/></w:r>)(.*?)(</w:p></w:footnote>)' % nid, re.S)
    return pat.sub(lambda m: m.group(1) + fruns([' ']) + fruns(parts) + m.group(3), xml)


f = replace_note(f, 2, aluno)
f = replace_note(f, 3, prof)
f = re.sub(r'<w:footnote w:id="4">.*?</w:footnote>', '', f, flags=re.S)
open(fpath, 'w', encoding='utf-8').write(f)

# content types para png
ct_path = os.path.join(OUT, '[Content_Types].xml')
ct = open(ct_path, encoding='utf-8').read()
if 'Extension="png"' not in ct:
    ct = ct.replace('<Default Extension="xml"', '<Default Extension="png" ContentType="image/png"/><Default Extension="xml"')
open(ct_path, 'w', encoding='utf-8').write(ct)

print('números alterados:', sorted(set(changed)))
print('figuras:', img_counter[0]); print('sobras:', list(AFTER_PAR), list(AFTER_TABLE))
