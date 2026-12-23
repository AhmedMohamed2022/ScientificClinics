// Fills the shared confirm dialog (Views/Shared/_ConfirmPostModal.cshtml) from the button that was clicked.
// Flowbite (data-modal-target / data-modal-toggle on the same button) is what actually opens the dialog.
//
//   data-confirm-post     = URL the POST goes to                       (required)
//   data-confirm-fields   = "name=value&name2=value2" -> hidden inputs  (optional)
//   data-confirm-message  = question shown in the dialog                (optional)
(function () {
    'use strict';

    document.addEventListener('click', function (e) {
        var trigger = e.target.closest ? e.target.closest('[data-confirm-post]') : null;
        if (!trigger) { return; }

        var form = document.getElementById('confirm-post-form');
        if (!form) { return; }

        form.setAttribute('action', trigger.getAttribute('data-confirm-post'));

        var message = document.getElementById('confirm-post-message');
        if (message) {
            message.textContent = trigger.getAttribute('data-confirm-message') || message.textContent;
        }

        var holder = document.getElementById('confirm-post-fields');
        if (holder) {
            holder.textContent = '';
            var fields = new URLSearchParams(trigger.getAttribute('data-confirm-fields') || '');
            fields.forEach(function (value, name) {
                var input = document.createElement('input');
                input.type = 'hidden';
                input.name = name;
                input.value = value;
                holder.appendChild(input);
            });
        }
    });
})();
