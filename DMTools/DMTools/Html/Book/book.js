/*
 * Lays the blocks of #source out on book pages (see book.css).
 *
 * Each top-level element of #source is a block. Blocks are added to the two columns of the current page
 * one by one; when a block no longer fits, a paragraph is split at a word so the page is filled, any other
 * block moves to a new page, and a header left alone at the bottom (.keep-next) moves with what follows it.
 *
 * #source carries data-title (shown on the first page) and data-footer (the chapter name in the footer).
 * When the layout is done, <html> gets the class "book-ready".
 */
(function () {
    'use strict';

    var MIN_WORDS_BEFORE_BREAK = 6;
    var MIN_ROWS_BEFORE_BREAK = 3;

    function el(tag, cls, text) {
        var e = document.createElement(tag);
        if (cls) e.className = cls;
        if (text) e.textContent = text;
        return e;
    }

    // The gold rule along the bottom of the page, curving down into the outer corner.
    var FOOTER_SVG =
        '<svg viewBox="0 0 216 12" preserveAspectRatio="none" xmlns="http://www.w3.org/2000/svg">' +
        '<path d="M0 6.2 H199 C204 6.2 206.5 7.6 209 10.2 L211 12" fill="none" stroke="#C9AD6A" stroke-width="0.45" stroke-opacity="0.85"/>' +
        '<path d="M0 7.1 H198.2 C202.8 7.1 205.2 8.4 207.4 10.7 L208.6 12" fill="none" stroke="#C9AD6A" stroke-width="0.18" stroke-opacity="0.6"/>' +
        '</svg>';

    function Book(source) {
        this.source = source;
        this.book = document.getElementById('book');
        this.title = source.getAttribute('data-title') || '';
        this.footer = source.getAttribute('data-footer') || '';
        this.pages = [];
    }

    Book.prototype.newPage = function () {
        var page = el('div', 'page');
        var head = el('div', 'page-head');
        if (this.pages.length === 0 && this.title) head.appendChild(el('h1', null, this.title));
        var cols = el('div', 'columns');
        var footer = el('div', 'footer');
        footer.innerHTML = FOOTER_SVG;
        // The small-caps font has no '|': draw it with the body font ("Part 1 | Customization Options").
        var footnote = el('span', 'footnote', this.footer);
        footnote.innerHTML = footnote.innerHTML.replace(/\s*\|\s*/g, '<span class="sep">|</span>');
        footer.appendChild(footnote);
        footer.appendChild(el('span', 'page-number'));
        page.appendChild(head);
        page.appendChild(cols);
        page.appendChild(footer);
        this.book.appendChild(page);
        this.pages.push(page);
        this.head = head;
        this.cols = cols;
        this.tableOnPage = false;
        // Blocks as wide as the page waiting for a new page go on top of it.
        var waiting = this.pendingWide || [];
        this.pendingWide = [];
        for (var i = 0; i < waiting.length; i++) head.appendChild(waiting[i]);
        this.fixColumns();
        // A table waiting for a column starts the new page.
        if (this.pendingFloat) {
            cols.appendChild(this.pendingFloat);
            this.pendingFloat.setAttribute('data-placed', '1');
            this.pendingFloat = null;
        }
        return cols;
    };

    // Fix the column box height so column-fill: auto fills the first column before the second.
    Book.prototype.fixColumns = function () {
        this.cols.style.height = '';
        this.cols.style.height = this.cols.clientHeight + 'px';
    };

    // A block as wide as the page (.wide, e.g. a class table with spell slots) sits above the two columns: on this page
    // while nothing is in its columns yet, else at the top of the next page, while the text goes on filling this one.
    Book.prototype.placeWide = function (block) {
        if (this.cols.children.length === 0) {
            this.head.appendChild(block);
            this.fixColumns();
            return;
        }
        this.pendingWide.push(block);
    };

    // True when the content no longer fits in the two columns (it spills into a third one, or below).
    // Decorations such as sidebar bars may reach a few pixels past a column: a third column is far wider.
    // In print, Chrome repeats a table's header row at the top of the next column; on screen it doesn't. A page
    // holding a split table is therefore measured with this much less height (a header row, and a little more).
    var TABLE_SLACK = 26;

    Book.prototype.overflows = function () {
        if (this.tableOnPage) {
            // max-height, not height: the column box is a flex item that grows to fill the page.
            var cols = this.cols;
            cols.style.maxHeight = (parseFloat(cols.style.height) - TABLE_SLACK) + 'px';
            this.tableOnPage = false;
            try { return this.overflows(); } finally { this.tableOnPage = true; cols.style.maxHeight = ''; }
        }
        var cols = this.cols;
        if (cols.scrollWidth > cols.clientWidth + 40) return true;
        var last = cols.lastElementChild;
        if (!last) return false;
        var box = cols.getBoundingClientRect();
        // A table's last rows can hang below the column while its box stays inside: check the last visible row too.
        var parts = [last];
        var rows = last.querySelectorAll ? last.querySelectorAll('tbody tr') : [];
        for (var r = rows.length - 1; r >= 0; r--) {
            if (rows[r].style.display !== 'none') { parts.push(rows[r]); break; }
        }
        for (var p = 0; p < parts.length; p++) {
            var rects = parts[p].getClientRects();
            for (var i = 0; i < rects.length; i++) {
                if (rects[i].right > box.right + 1 || rects[i].bottom > box.bottom + 1) return true;
            }
        }
        return false;
    };

    // Splits innerHTML at the spaces that are not inside an element, so tags are never cut.
    function words(html) {
        var out = [], cur = '', depth = 0, inTag = false;
        for (var i = 0; i < html.length; i++) {
            var c = html.charAt(i);
            if (c === '<') {
                inTag = true;
                if (html.charAt(i + 1) === '/') depth--; else depth++;
            } else if (c === '>') {
                inTag = false;
                if (html.charAt(i - 1) === '/') depth--; // <br/>
            }
            if (c === ' ' && !inTag && depth === 0) {
                if (cur) out.push(cur);
                cur = '';
            } else {
                cur += c;
            }
        }
        if (cur) out.push(cur);
        return out;
    }

    // Keeps in `p` as many words as fit on the page (or pass `fits`, when given) and returns a new paragraph with the
    // rest, or null when fewer than `minWords` fit (the paragraph then moves whole to the next page).
    Book.prototype.split = function (p, minWords, fits) {
        var self = this;
        fits = fits || function () { return !self.overflows(); };
        var html = p.innerHTML, w = words(html);
        var lo = 0, hi = w.length - 1;
        while (lo < hi) {
            var mid = Math.ceil((lo + hi) / 2);
            p.innerHTML = w.slice(0, mid).join(' ');
            if (fits()) lo = mid; else hi = mid - 1;
        }
        if (lo < minWords) { p.innerHTML = html; return null; }
        p.innerHTML = w.slice(0, lo).join(' ');
        var rest = p.cloneNode(false);
        rest.removeAttribute('id');
        rest.classList.add('cont');
        rest.innerHTML = w.slice(lo).join(' ');
        return rest;
    };

    // Keeps in the table block as many rows as fit on the page and returns a new block with the rest of the rows
    // under a copy of the header row, or null when fewer than `minRows` fit (the table then moves to the next page).
    Book.prototype.splitTable = function (block, minRows) {
        var table = block.querySelector('table'), tbody = table && table.tBodies[0];
        if (!tbody || tbody.rows.length < 2) return null;
        var rows = Array.prototype.slice.call(tbody.rows);
        function show(n) { for (var i = 0; i < rows.length; i++) rows[i].style.display = i < n ? '' : 'none'; }
        var lo = 0, hi = rows.length - 1;
        while (lo < hi) {
            var mid = Math.ceil((lo + hi) / 2);
            show(mid);
            if (this.overflows()) hi = mid - 1; else lo = mid;
        }
        show(rows.length);
        if (lo < minRows) return null;

        var rest = block.cloneNode(false);
        rest.classList.add('cont');
        var restTable = table.cloneNode(false);
        if (table.tHead) restTable.appendChild(table.tHead.cloneNode(true));
        var restBody = tbody.cloneNode(false);
        for (var i = lo; i < rows.length; i++) restBody.appendChild(rows[i]);
        // Hidden rows don't always lay out like absent ones (the repeated header row): measure again, and give back
        // rows until the page really fits.
        while (this.overflows() && tbody.rows.length > minRows) restBody.insertBefore(tbody.rows[tbody.rows.length - 1], restBody.firstChild);
        if (this.overflows()) {
            while (restBody.rows.length) tbody.appendChild(restBody.rows[0]);
            return null;
        }
        restTable.appendChild(restBody);
        rest.appendChild(restTable);
        return rest;
    };

    // ── Columns ─────────────────────────────────────────────────────────

    function rects(el) {
        var all = el.getClientRects(), out = [];
        for (var i = 0; i < all.length; i++) if (all[i].height > 0.5) out.push(all[i]);
        return out;
    }
    function firstRect(el) { var r = rects(el); return r.length ? r[0] : null; }
    function lastRect(el) { var r = rects(el); return r.length ? r[r.length - 1] : null; }

    // The column of the page a box starts in: 0, 1, or 2 when it is past the page.
    Book.prototype.columnOf = function (rect) {
        var box = this.cols.getBoundingClientRect();
        if (rect.left >= box.right - 1) return 2;
        return rect.left > box.left + box.width / 2 ? 1 : 0;
    };

    // True when `block` starts in a later column than the end of the block before it.
    Book.prototype.startsNewColumn = function (block) {
        var prev = block.previousElementSibling;
        if (!prev) return false;
        var a = lastRect(prev), b = firstRect(block);
        return !!(a && b) && this.columnOf(b) > this.columnOf(a);
    };

    // The headings (.keep-next) just before `block`: the first of them, or null.
    function keptBefore(block) {
        var first = null, prev = block.previousElementSibling;
        while (prev && prev.classList.contains('keep-next')) { first = prev; prev = prev.previousElementSibling; }
        return first;
    }

    // A heading left at the bottom of a column, its text in the next one: it moves to the top of that column too.
    Book.prototype.keepHeadingsInColumn = function (block) {
        var first = keptBefore(block);
        if (first && this.startsNewColumn(block)) first.style.breakBefore = 'column';
    };

    // A table that would leave the end of a column empty (.float: the class table, as tall as half a page) waits while
    // the text goes on filling the column, then starts the next column (newPage places it on top of a new page).
    // Returns true when the table was set aside.
    Book.prototype.setAsideFloat = function (block, overflowing) {
        if (!block.classList.contains('float') || block.getAttribute('data-placed') || this.pendingFloat || this.cols.children.length === 1) return false;
        if (!overflowing) {
            var prev = block.previousElementSibling, a = prev && lastRect(prev);
            if (!a || !this.startsNewColumn(block) || this.cols.getBoundingClientRect().bottom - a.bottom < 60) return false;
        }
        this.cols.removeChild(block);
        this.pendingFloat = block;
        return true;
    };

    // While a table waits: when `block` reaches the next column, the table goes there first. A paragraph running into the
    // next column is split where the column ends. Returns the rest of the paragraph to lay out next, or null.
    Book.prototype.placeFloat = function (block) {
        var float = this.pendingFloat;
        if (!float) return null;
        var first = firstRect(block), last = lastRect(block);
        if (!first || !last) return null;
        var self = this, startCol = this.columnOf(first);
        var before = keptBefore(block) || block;

        if (this.startsNewColumn(before)) {
            this.cols.insertBefore(float, before);
        } else if (block.tagName === 'P' && this.columnOf(last) > startCol) {
            var rest = this.split(block, 1, function () { var r = lastRect(block); return !!r && self.columnOf(r) === startCol; });
            if (!rest) return null;
            this.cols.insertBefore(float, block.nextSibling);
            this.pendingFloat = null;
            float.setAttribute('data-placed', '1');
            return rest;
        } else {
            return null;
        }
        this.pendingFloat = null;
        float.setAttribute('data-placed', '1');
        return null;
    };

    Book.prototype.layout = function () {
        var queue = Array.prototype.slice.call(this.source.children);
        this.newPage();

        while (queue.length || this.pendingFloat) {
            if (!queue.length) {
                // The text ended before the waiting table found its column: it comes last.
                queue.push(this.pendingFloat);
                this.pendingFloat.setAttribute('data-placed', '1');
                this.pendingFloat = null;
            }
            var block = queue.shift();
            if (block.classList.contains('page-break')) {
                // What follows starts a new page (a new class). A table still waiting belongs to what came before: it is
                // placed first.
                if (this.pendingFloat) {
                    var waitingFloat = this.pendingFloat;
                    this.pendingFloat = null;
                    waitingFloat.setAttribute('data-placed', '1');
                    queue.unshift(block);
                    queue.unshift(waitingFloat);
                    continue;
                }
                if (this.pendingWide.length) this.newPage();
                if (this.cols.children.length || this.head.querySelector('.wide')) this.newPage();
                continue;
            }
            if (block.classList.contains('wide')) { this.placeWide(block); continue; }
            this.cols.appendChild(block);
            if (block.classList.contains('split')) this.tableOnPage = true;

            var overflowing = this.overflows();
            if (this.setAsideFloat(block, overflowing)) continue;
            if (!overflowing) {
                var restOfParagraph = this.placeFloat(block);
                if (restOfParagraph) { queue.unshift(restOfParagraph); continue; }
                this.keepHeadingsInColumn(block);
                overflowing = this.overflows();
            }
            if (!overflowing) continue;

            var alone = this.cols.children.length === 1;

            if (block.tagName === 'P') {
                var rest = this.split(block, alone ? 1 : MIN_WORDS_BEFORE_BREAK);
                if (rest) { queue.unshift(rest); this.newPage(); continue; }
            }

            if (block.classList.contains('split')) {
                var restRows = this.splitTable(block, alone ? 1 : MIN_ROWS_BEFORE_BREAK);
                if (restRows) { queue.unshift(restRows); this.newPage(); continue; }
            }

            if (alone) { this.newPage(); continue; } // bigger than a page: keep it rather than loop forever

            this.cols.removeChild(block);
            queue.unshift(block);
            // The headings just before it go along (unless they are all that is on the page).
            var prev = this.cols.lastElementChild;
            while (prev && prev.classList.contains('keep-next') && this.cols.children.length > 1) {
                var before = prev.previousElementSibling;
                this.cols.removeChild(prev);
                prev.style.breakBefore = '';
                queue.unshift(prev);
                prev = before;
            }
            this.newPage();
        }

        // A wide block still waiting gets a page of its own. Drop a trailing empty page (but not one holding a wide block),
        // then number the pages (page 1 is a right-hand page).
        if (this.pendingWide.length) this.newPage();
        var lastPage = this.pages[this.pages.length - 1];
        if (this.pages.length > 1 && lastPage.querySelector('.columns').children.length === 0 && !lastPage.querySelector('.page-head .wide'))
            this.book.removeChild(this.pages.pop());
        for (var i = 0; i < this.pages.length; i++) {
            this.pages[i].classList.add(i % 2 === 0 ? 'odd' : 'even');
            this.pages[i].querySelector('.page-number').textContent = String(i + 1);
        }
        this.source.parentNode.removeChild(this.source);
    };

    function run() {
        var source = document.getElementById('source');
        if (!source) return;
        new Book(source).layout();
        document.documentElement.classList.add('book-ready');
    }

    function start() {
        if (document.fonts && document.fonts.ready) document.fonts.ready.then(run, run);
        else run();
    }

    if (document.readyState === 'complete') start();
    else window.addEventListener('load', start);
})();
