// Small, dependency-free helpers shared by every page. jQuery is no longer used.

document.addEventListener('click', (event) => {
    const toggle = event.target.closest('[data-mrs-toggle="sidebar"]');

    if (toggle) {
        document.getElementById('sidebar')?.classList.toggle('is-open');
    }
});

// Opt-in confirmation for destructive posts: <form data-mrs-confirm="Are you sure?">
document.addEventListener('submit', (event) => {
    const form = event.target;
    const message = form instanceof HTMLFormElement ? form.dataset.mrsConfirm : null;

    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
