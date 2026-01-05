/*!
  custom.js — helpers for printing, exporting and client-side PDF generation
  Place at wwwroot/js/custom.js
*/
(function () {
    'use strict';

    function qs(sel, root) { return (root || document).querySelector(sel); }
    function qsa(sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); }

    // Print whole page (browser dialog)
    function printPage() { window.print(); }

    // Print specific element in a new window (fallback)
    function printElement(selector) {
        var el = qs(selector);
        if (!el) { window.print(); return; }
        var clone = el.cloneNode(true);
        var popup = window.open('', '_blank', 'toolbar=0,location=0,menubar=0');
        if (!popup) { window.print(); return; }
        popup.document.open();
        popup.document.write('<html><head><title>Print</title>');
        popup.document.write('<link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/css/bootstrap.min.css">');
        popup.document.write('<style>body{font-family:Arial,Helvetica,sans-serif;padding:20px;} table{width:100%;border-collapse:collapse;} table th, table td{border:1px solid #ddd; padding:6px;}</style>');
        popup.document.write('</head><body>');
        popup.document.write(clone.outerHTML);
        popup.document.write('</body></html>');
        popup.document.close();
        setTimeout(function () { popup.focus(); popup.print(); }, 300);
    }

    // Download CSV helper
    function downloadCSV(csv, filename) {
        var blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
        if (navigator.msSaveBlob) { navigator.msSaveBlob(blob, filename); }
        else {
            var link = document.createElement("a");
            if (link.download !== undefined) {
                var url = URL.createObjectURL(blob);
                link.setAttribute("href", url);
                link.setAttribute("download", filename);
                link.style.visibility = 'hidden';
                document.body.appendChild(link);
                link.click();
                document.body.removeChild(link);
            }
        }
    }

    // Export table to CSV
    function exportTableToCSV(selector, filename) {
        var table = qs(selector);
        if (!table) { alert('Table not found: ' + selector); return; }
        var rows = Array.prototype.slice.call(table.querySelectorAll('tr'));
        var csv = rows.map(function (row) {
            var cols = Array.prototype.slice.call(row.querySelectorAll('th,td'));
            return cols.map(function (col) {
                var txt = col.innerText.replace(/\r?\n|\r/g, ' ').replace(/\s+/g, ' ').trim();
                if (txt.indexOf('"') !== -1) txt = txt.replace(/"/g, '""');
                return '"' + txt + '"';
            }).join(',');
        }).join('\r\n');
        downloadCSV(csv, filename);
    }

    // Client-side: save element as PDF using html2canvas + jsPDF
    async function saveElementAsPdf(selector, filename) {
        var el = qs(selector);
        if (!el) {
            alert('Element not found: ' + selector);
            return;
        }

        // check for html2canvas and jsPDF
        var html2canvasAvailable = typeof html2canvas !== 'undefined';
        var jsPDFCtor = null;
        if (window.jspdf && window.jspdf.jsPDF) jsPDFCtor = window.jspdf.jsPDF;
        else if (window.jsPDF) jsPDFCtor = window.jsPDF;
        else jsPDFCtor = null;

        if (!html2canvasAvailable || !jsPDFCtor) {
            alert('PDF libraries not loaded. Make sure html2canvas and jsPDF are included before custom.js (they are in _Layout).');
            return;
        }

        try {
            // Use a higher scale for better quality
            const canvas = await html2canvas(el, { scale: 2, useCORS: true, logging: false });
            const imgData = canvas.toDataURL('image/jpeg', 0.95);

            // Create jsPDF document
            const pdfDoc = new jsPDFCtor('p', 'mm', 'a4');

            // Page size in mm
            const pageWidth = pdfDoc.internal.pageSize.getWidth();
            const pageHeight = pdfDoc.internal.pageSize.getHeight();

            // Convert px to mm (approx, at 96dpi)
            const pxToMm = (px) => px * 0.264583;

            const imgWidthMm = pxToMm(canvas.width);
            const imgHeightMm = pxToMm(canvas.height);

            const margin = 10; // mm
            const maxWidth = pageWidth - margin * 2;
            const scale = Math.min(1, maxWidth / imgWidthMm);
            const renderWidth = imgWidthMm * scale;
            const renderHeight = imgHeightMm * scale;

            if (renderHeight <= (pageHeight - margin * 2)) {
                pdfDoc.addImage(imgData, 'JPEG', margin, margin, renderWidth, renderHeight, undefined, 'FAST');
            } else {
                // multi-page handling: slice the canvas vertically into page-sized pieces
                let remainingPx = canvas.height;
                let srcY = 0;

                // compute page height in px for the given scale
                const pageHeightPx = Math.floor((pageHeight - margin * 2) / (pxToMm(1)) / scale);

                while (remainingPx > 0) {
                    const tmpCanvas = document.createElement('canvas');
                    tmpCanvas.width = canvas.width;
                    tmpCanvas.height = Math.min(pageHeightPx, remainingPx);
                    const ctx = tmpCanvas.getContext('2d');
                    ctx.drawImage(canvas, 0, srcY, canvas.width, tmpCanvas.height, 0, 0, tmpCanvas.width, tmpCanvas.height);
                    const tmpData = tmpCanvas.toDataURL('image/jpeg', 0.95);
                    const tmpHeightMm = pxToMm(tmpCanvas.height) * scale;
                    pdfDoc.addImage(tmpData, 'JPEG', margin, margin, renderWidth, tmpHeightMm, undefined, 'FAST');

                    remainingPx -= tmpCanvas.height;
                    srcY += tmpCanvas.height;
                    if (remainingPx > 0) pdfDoc.addPage();
                }
            }

            pdfDoc.save(filename || 'document.pdf');
        } catch (err) {
            console.error('saveElementAsPdf error', err);
            alert('Failed to create PDF: ' + (err && err.message ? err.message : err));
        }
    }

    // Simple table/text search: filters visible rows
    function initSearch() {
        qsa('input[data-table-filter]').forEach(function (input) {
            var target = input.getAttribute('data-table-filter');
            input.addEventListener('input', function () {
                var term = input.value.trim().toLowerCase();
                var table = qs(target);
                if (!table) return;
                Array.prototype.forEach.call(table.tBodies[0].rows, function (row) {
                    var text = row.textContent.replace(/\s+/g, ' ').toLowerCase();
                    row.style.display = term === '' || text.indexOf(term) !== -1 ? '' : 'none';
                });
            });
        });
    }

    // Expose functions
    window.tecan = window.tecan || {};
    window.tecan.printPage = printPage;
    window.tecan.printElement = printElement;
    window.tecan.exportTableToCSV = exportTableToCSV;
    window.tecan.saveElementAsPdf = saveElementAsPdf;
    window.tecan.initSearch = initSearch;

    // Wire up when DOM ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () { initSearch(); });
    } else {
        initSearch();
    }
})();