document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll(".table-responsive > table").forEach(function (table) {
        const headers = Array.from(table.querySelectorAll("thead th")).map(function (th) {
            return th.textContent.trim();
        });

        if (headers.length === 0) {
            return;
        }

        table.querySelectorAll("tbody tr").forEach(function (row) {
            Array.from(row.children).forEach(function (cell, index) {
                if (headers[index] && !cell.hasAttribute("data-label")) {
                    cell.setAttribute("data-label", headers[index]);
                }
            });
        });
    });
});