#!/usr/bin/env python3
"""Typesets manuscript.md as a book PDF (Gone-Quiet.pdf) with LuaLaTeX.

Usage: python3 docs/lore/novella/build_pdf.py
Needs TeX Live (lualatex, EB Garamond). Fonts embedded: EB Garamond (OFL 1.1, from TeX Live) and
Cinzel (OFL 1.1, the game's own copy in Assets/StarForge/UI/Fonts). The build runs in a temp folder;
only the PDF is written beside this script.
"""
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(HERE, "manuscript.md")
OUT = os.path.join(HERE, "Gone-Quiet.pdf")
CINZEL = os.path.join(REPO, "Assets", "StarForge", "UI", "Fonts") + os.sep

TITLE = "Gone Quiet"

# The six parts of the Great Liturgy as the lore tells them (starforge-lore.md, section 4):
# set under each part's title.
RITE = {
    "The First Star": ("A celebrant holds the mirror-dish under the oculus until it catches the first star. "
                       "Only then may the rite begin."),
    "The Darkening": ("As the chant begins, every lamp in the hall is put out one by one, the people's with them. "
                      "The hall waits in the dark under the open oculus."),
    "The Readings": "Lectors recite in the Old Language, by heart and in the dark, from the three books.",
    "The Litany of Names": ("The cantor sings the names of the stars and then the names of the year's dead, "
                            "and the people answer each name."),
    "The Taking of the Light": ("At the night's height the screen's doors open on the first flame anyone has seen "
                                "since the Darkening. Nothing is eaten and nothing is asked for: the light is "
                                "received and given on."),
    "The Dismissal": ("Chant and long silences go on until the world's own sun rises. Lauds ends the rite, and "
                      "the people go home into daylight carrying their lamps lit."),
}
ORDINAL = ["first", "second", "third", "fourth", "fifth", "sixth"]

OPENERS = set(" \t\n([{\u2014\u2013")


def smart_quotes(s):
    """Straight quotes to curly. An asterisk (italic marker) is looked through."""
    out = []
    n = len(s)
    for i, ch in enumerate(s):
        if ch not in "\"'":
            out.append(ch)
            continue
        j = i - 1
        while j >= 0 and s[j] == "*":
            j -= 1
        k = i + 1
        while k < n and s[k] == "*":
            k += 1
        prev = s[j] if j >= 0 else ""
        nxt = s[k] if k < n else ""
        prev_out = out[-1] if out else ""
        if ch == "'" and prev.isalnum() and nxt.isalnum():
            out.append("\u2019")  # apostrophe inside a word
            continue
        opening = (prev == "" or prev in " \t\n([{" or prev_out in "\u201c\u2018" or
                   (prev in "\u2014\u2013" and nxt.isalnum()))
        if ch == '"':
            out.append("\u201c" if opening else "\u201d")
        else:
            out.append("\u2018" if opening else "\u2019")
    t = "".join(out)
    # A hair of space between a double and a single quote that meet.
    t = t.replace("\u201c\u2018", "\u201c\\kern0.05em{}\u2018").replace("\u2019\u201d", "\u2019\\kern0.05em{}\u201d")
    return t


def tex_escape(s):
    for a, b in (("\\", "\\textbackslash{}"), ("&", "\\&"), ("%", "\\%"), ("$", "\\$"), ("#", "\\#"),
                 ("_", "\\_"), ("{", "\\{"), ("}", "\\}"), ("~", "\\textasciitilde{}"),
                 ("^", "\\textasciicircum{}")):
        s = s.replace(a, b)
    return s


def inline(s):
    s = tex_escape(s)
    s = smart_quotes(s)
    # Italics (Old Language, names scratched in iron) are never hyphenated: LuaTeX keeps the minimum per glyph.
    s = re.sub(r"\*(.+?)\*", r"\\emph{{\\lefthyphenmin=62 \\righthyphenmin=62 \1}}", s)
    return s


def is_inset(p):
    """A paragraph that is one italic run: a letter, a line scratched in stone."""
    return p.startswith("*") and p.endswith("*") and p.count("*") == 2


def first_para(p):
    """Drop capital on a scene's first paragraph (not when it opens on a quotation mark)."""
    m = re.match(r"([A-Za-z])([A-Za-z\u2019']*)(.*)", p, re.S)
    if not m:
        return "\\noindent " + inline(p)
    return "\\lettrine[lines=2,findent=1.5pt,nindent=0pt,loversize=0.06]{\\dropfont %s}{%s}%s" % (
        m.group(1), inline(m.group(2)), inline(m.group(3)))


def parse(md):
    parts = []
    cur_part = cur_scene = None
    for block in re.split(r"\n\s*\n", md):
        b = block.strip()
        if not b or b == "---":
            continue
        m = re.match(r"## Part (\w+): (.+)$", b)
        if m:
            cur_part = {"num": m.group(1), "title": m.group(2), "scenes": []}
            parts.append(cur_part)
            cur_scene = None
            continue
        m = re.match(r"### (\d+)$", b)
        if m and cur_part is not None:
            cur_scene = {"num": int(m.group(1)), "paras": []}
            cur_part["scenes"].append(cur_scene)
            continue
        if cur_scene is not None:
            cur_scene["paras"].append(" ".join(b.split("\n")))
    return parts


PREAMBLE = r"""
\documentclass[11pt,twoside,openright]{book}
\usepackage[paperwidth=148mm,paperheight=210mm,inner=21mm,outer=17mm,top=21mm,bottom=23mm,headsep=6mm,footskip=9mm]{geometry}
\usepackage[british]{babel}
\usepackage{fontspec}
\setmainfont{EB Garamond}[Numbers=OldStyle,Ligatures=TeX]
\newfontfamily\titlefont{Cinzel}[Path=@CINZEL@,Extension=.ttf,UprightFont=*-Regular,BoldFont=*-Bold]
\newcommand{\dropfont}{\titlefont}
\usepackage[final,tracking=true]{microtype}
\usepackage{xcolor}
\definecolor{star}{RGB}{58,96,140}
\definecolor{ink}{RGB}{28,28,30}
\color{ink}
\usepackage{tikz}
\usepackage{lettrine}
\usepackage{fancyhdr}
\usepackage[hidelinks,pdftitle={Gone Quiet},pdfsubject={A Quenchstone novella},bookmarksnumbered=false]{hyperref}
\usepackage{bookmark}

\linespread{1.06}
\setlength{\parindent}{1.25em}
\setlength{\parskip}{0pt}
\widowpenalty=10000 \clubpenalty=10000 \brokenpenalty=1000
\raggedbottom
\frenchspacing
\emergencystretch=1.5em
\hyphenpenalty=600

% The Brightest Star: a four-point glint.
\newcommand{\glint}[1][1]{\tikz[baseline=-0.6ex,scale=#1]{\fill[star] (0,0.5)--(0.055,0.055)--(0.5,0)--(0.055,-0.055)--(0,-0.5)--(-0.055,-0.055)--(-0.5,0)--(-0.055,0.055)--cycle;}}
\newcommand{\ornament}{\par\vspace{1.1\baselineskip}\noindent\hfil{\color{star}\rule[0.45ex]{9mm}{0.3pt}}\hspace{2.5mm}\glint[0.55]\hspace{2.5mm}{\color{star}\rule[0.45ex]{9mm}{0.3pt}}\hfil\par\vspace{1.1\baselineskip}}

\newcommand{\booktitlemark}{}
\newcommand{\parttitlemark}{}
\pagestyle{fancy}
\fancyhf{}
\renewcommand{\headrulewidth}{0pt}
\fancyhead[CE]{\footnotesize\titlefont\textls[160]{GONE QUIET}}
\fancyhead[CO]{\footnotesize\titlefont\textls[160]{\MakeUppercase{\parttitlemark}}}
\fancyfoot[C]{\small\thepage}
\fancypagestyle{opening}{\fancyhf{}\fancyfoot[C]{\small\thepage}}

\newcommand{\bookpart}[4]{% number word, title, rite text, ordinal
  \cleardoublepage\thispagestyle{empty}%
  \renewcommand{\parttitlemark}{#2}%
  \pdfbookmark[0]{Part #1: #2}{part#1}%
  \phantomsection\label{part:#1}%
  \null\vspace{0.2\textheight}
  \begin{center}
  {\titlefont\small\color{star}\textls[220]{\MakeUppercase{Part #1}}}\par
  \vspace{7mm}
  {\titlefont\fontsize{21}{26}\selectfont\textls[60]{\MakeUppercase{#2}}}\par
  \vspace{9mm}
  \glint[1.1]\par
  \vspace{11mm}
  \begin{minipage}{0.74\textwidth}\centering\itshape\small #3\par
  \vspace{3mm}\upshape\footnotesize\textsc{the great liturgy, the #4 part}\end{minipage}
  \end{center}
  \clearpage\thispagestyle{empty}\null\clearpage}

\newcommand{\scene}[1]{%
  \clearpage\thispagestyle{opening}%
  \pdfbookmark[1]{#1}{scene#1}%
  \null\vspace{17mm}
  \begin{center}{\titlefont\fontsize{15}{18}\selectfont\color{star}#1}\par\vspace{2.5mm}\glint[0.4]\end{center}
  \vspace{8mm}}

\newenvironment{inset}{\par\vspace{0.55\baselineskip}\begingroup\leftskip=1.6em\rightskip=1.6em\parindent=0pt\itshape}{\par\endgroup\vspace{0.55\baselineskip}}

\begin{document}
\frontmatter
\pagestyle{empty}

% Half title
\null\vspace{0.28\textheight}
\begin{center}{\titlefont\Large\textls[200]{GONE QUIET}}\end{center}
\clearpage\null\clearpage

% Title page
\null\vspace{0.16\textheight}
\begin{center}
\glint[2.2]\par
\vspace{14mm}
{\titlefont\fontsize{30}{36}\selectfont\textls[140]{GONE}}\par\vspace{3mm}
{\titlefont\fontsize{30}{36}\selectfont\textls[140]{QUIET}}\par
\vspace{12mm}
{\color{star}\rule{16mm}{0.4pt}}\par
\vspace{8mm}
{\itshape\large A novella of Vesper}\par
\vfill
{\titlefont\footnotesize\textls[220]{QUENCHSTONE}}
\end{center}
\clearpage

% Epigraph: the Host-oath (old-language.md, section 9)
\null\vspace{0.22\textheight}
\begin{center}\begin{minipage}{0.8\textwidth}
\itshape Brighteste Sterrethe under, handthewith which holdeth and handthewith which blesseth, oathminam hosttheto sweareit: wingminin standan, tidentham holdan, fieldthefrem ne gangan, til loosed am.\par
\vspace{5mm}
\upshape\small Under the Brightest Star, by the hand that holds and the hand that blesses, I swear my oath to the Host: to stand in my wing, to keep the hours, and not to go from the field until I am released.\par
\vspace{5mm}
\hfill\footnotesize\textsc{the host-oath}
\end{minipage}\end{center}
\clearpage

% Contents
\null\vspace{17mm}
\begin{center}{\titlefont\large\textls[200]{CONTENTS}}\par\vspace{2.5mm}\glint[0.4]\end{center}
\vspace{10mm}
@TOC@
\clearpage

\mainmatter
\pagestyle{fancy}
"""

END = r"""
\clearpage\thispagestyle{empty}
\null\vfill
\begin{center}\glint[0.6]\par\vspace{5mm}
{\footnotesize\itshape Set in EB Garamond, with titles in Cinzel.\\ Both typefaces are released under the SIL Open Font License.}
\end{center}
\end{document}
"""


def build_tex(parts):
    toc = ["\\begin{center}\\begin{minipage}{0.86\\textwidth}"]
    for p in parts:
        first, last = p["scenes"][0]["num"], p["scenes"][-1]["num"]
        toc.append("\\noindent{\\titlefont\\footnotesize\\color{star}\\textls[160]{\\MakeUppercase{Part %s}}}\\par\\vspace{0.6mm}"
                   % p["num"])
        toc.append("\\noindent\\hyperref[part:%s]{%s}\\enspace{\\small\\itshape scenes %d\u2013%d}\\dotfill\\pageref{part:%s}\\par\\vspace{4.2mm}"
                   % (p["num"], inline(p["title"]), first, last, p["num"]))
    toc.append("\\end{minipage}\\end{center}")
    body = []
    for i, p in enumerate(parts):
        body.append("\\bookpart{%s}{%s}{%s}{%s}" % (p["num"], inline(p["title"]),
                                                   inline(RITE.get(p["title"], "")), ORDINAL[i]))
        for sc in p["scenes"]:
            body.append("\\scene{%d}" % sc["num"])
            first = True
            in_inset = False
            for para in sc["paras"]:
                if is_inset(para):
                    if not in_inset:
                        body.append("\\begin{inset}")
                        in_inset = True
                    else:
                        body.append("\\par\\vspace{0.35\\baselineskip}")
                    body.append("{\\upshape\\itshape %s}" % inline(para[1:-1]))
                    first = False
                    continue
                if in_inset:
                    body.append("\\end{inset}")
                    in_inset = False
                    body.append("\\noindent " + inline(para) if False else inline(para))
                    body.append("")
                    continue
                body.append(first_para(para) if first else inline(para))
                body.append("")
                first = False
            if in_inset:
                body.append("\\end{inset}")
    tex = PREAMBLE.replace("@CINZEL@", CINZEL).replace("@TOC@", "\n".join(toc))
    return tex + "\n".join(body) + END


def main():
    parts = parse(open(SRC, encoding="utf-8").read())
    if not parts:
        sys.exit("no parts found in manuscript.md")
    tex = build_tex(parts)
    tmp = tempfile.mkdtemp(prefix="gonequiet_")
    try:
        with open(os.path.join(tmp, "book.tex"), "w", encoding="utf-8") as f:
            f.write(tex)
        for _ in range(3):
            r = subprocess.run(["lualatex", "-interaction=nonstopmode", "-halt-on-error", "book.tex"],
                               cwd=tmp, capture_output=True, text=True)
            if r.returncode != 0:
                print(r.stdout[-3000:])
                sys.exit("lualatex failed")
        shutil.copyfile(os.path.join(tmp, "book.pdf"), OUT)
        log = open(os.path.join(tmp, "book.log"), encoding="utf-8", errors="replace").read()
        pages = re.search(r"Output written on book\.pdf \((\d+) pages", log)
        over = len(re.findall(r"Overfull \\hbox", log))
        missing = sorted(set(re.findall(r"Missing character: There is no (\S+)", log)))
        print("pages:", pages.group(1) if pages else "?", "| overfull lines:", over, "| missing glyphs:", missing or "none")
        print("scenes:", sum(len(p["scenes"]) for p in parts), "| written:", OUT)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    main()
