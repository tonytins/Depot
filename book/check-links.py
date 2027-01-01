#!/usr/bin/env python3
"""Checks the built book's links, which mdBook doesn't.

Usage: check-links.py [built book]

Follows links between pages, to headings, and to pictures, and links to files in this repository on GitHub.
Links to other sites aren't followed.
"""

import sys
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urlsplit

REPOSITORY = Path(__file__).resolve().parent.parent
ON_GITHUB = ("https://github.com/tonytins/Depot/blob/main/", "https://github.com/tonytins/Depot/tree/main/")

# mdBook makes these from the other pages: every page in one, the sidebar, and the page for a missing address.
MADE_BY_MDBOOK = {"print.html", "toc.html", "404.html"}


class Page(HTMLParser):
    """A page's headings and other ids, and the links in its text."""

    def __init__(self, path):
        super().__init__()
        self.ids, self.links, self.in_text = set(), [], False
        self.feed(path.read_text(encoding="utf-8"))

    def handle_starttag(self, tag, attributes):
        attributes = dict(attributes)
        if tag == "main":
            self.in_text = True
        if attributes.get("id"):
            self.ids.add(attributes["id"])
        link = attributes.get("href" if tag == "a" else "src")
        if self.in_text and link is not None:
            self.links.append(link)

    def handle_endtag(self, tag):
        if tag == "main":
            self.in_text = False


def is_broken(link, page, pages):
    for start in ON_GITHUB:
        if link.startswith(start):
            return not (REPOSITORY / unquote(urlsplit(link[len(start):]).path)).exists()

    parts = urlsplit(link)
    if parts.scheme or parts.netloc:
        return False

    target = (page.parent / unquote(parts.path)).resolve() if parts.path else page
    if target not in pages:
        return not target.is_file()
    return bool(parts.fragment) and unquote(parts.fragment) not in pages[target].ids


def main():
    book = Path(sys.argv[1] if len(sys.argv) > 1 else REPOSITORY / "artifacts/book").resolve()
    pages = {path: Page(path) for path in sorted(book.rglob("*.html")) if path.name not in MADE_BY_MDBOOK}
    if not pages:
        sys.exit(f"{book} has no pages. Build the book first, with: mdbook build book")

    broken = [(page, link) for page in pages for link in pages[page].links if is_broken(link, page, pages)]
    for page, link in broken:
        print(f"{page.relative_to(book)}: {link} goes nowhere", file=sys.stderr)
    if broken:
        sys.exit(1)
    print(f"Every link works, in {len(pages)} page{'' if len(pages) == 1 else 's'}.")


if __name__ == "__main__":
    main()
