(function () {
    "use strict";

    var modalEl = document.getElementById("sf-shortcuts-modal");
    if (!modalEl) {
        return;
    }

    function isEditableTarget(target) {
        if (!target || !(target instanceof Element)) {
            return false;
        }
        var tag = target.tagName;
        return tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || target.isContentEditable;
    }

    document.addEventListener("keydown", function (event) {
        if (event.key !== "?" || event.ctrlKey || event.metaKey || event.altKey) {
            return;
        }
        if (isEditableTarget(event.target) || !window.bootstrap) {
            return;
        }
        event.preventDefault();
        window.bootstrap.Modal.getOrCreateInstance(modalEl).toggle();
    });
})();
