/* wwwroot/js/modalHelpers.js */
window.blazorHelpers = {
    removeModalBackdrop: function () {
        try {
            // remove any remaining .modal-backdrop elements and modal-open body class
            document.querySelectorAll('.modal-backdrop').forEach(function (el) { el.remove(); });
            document.body.classList.remove('modal-open');
            // also ensure no inline overflow hidden remains
            document.body.style.overflow = '';
        } catch (e) {
            // swallow
        }
    },
    setRegistrationModalScrollLock: function (locked) {
        document.body.classList.toggle('registration-modal-open', Boolean(locked));
        document.body.style.overflow = locked ? 'hidden' : '';
        document.body.style.height = locked ? '100dvh' : '';
    }
};