// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(() => {
    document.documentElement.classList.add('has-ui-js');
    const filters = document.querySelector('.catalog-filter-disclosure');
    if (filters) {
        const compact = window.matchMedia('(max-width: 899px)');
        filters.open = !compact.matches;
        compact.addEventListener('change', event => filters.open = !event.matches);
    }
    document.querySelectorAll('[data-password-toggle]').forEach(button => {
        button.addEventListener('click', () => {
            const field = document.getElementById(button.dataset.passwordToggle);
            if (!field) return;
            const show = field.type === 'password';
            field.type = show ? 'text' : 'password';
            button.textContent = show ? 'Ẩn' : 'Hiện';
            button.setAttribute('aria-pressed', String(show));
        });
    });
    const checkout = document.getElementById('checkout-form');
    if (checkout) {
        const points = document.getElementById('Input_UsedPoints');
        const total = document.getElementById('checkout-total');
        const discount = document.getElementById('checkout-discount');
        const money = value => value.toLocaleString('en-US') + 'đ';
        const update = () => {
            const used = Math.min(Number(points.max), Math.max(0, Number(points.value) || 0)) * 100;
            total.textContent = money(Number(checkout.dataset.subtotal) + Number(checkout.dataset.ship) - used);
            discount.textContent = money(used);
        };
        points.addEventListener('input', update);
        update();
        const saved = document.getElementById('saved-address');
        if (saved) {
            const name = document.getElementById('Input_ReceiverName');
            const phone = document.getElementById('Input_ReceiverPhone');
            const address = document.getElementById('Input_Address');
            const matching = [...saved.options].find(option => option.value && option.dataset.name === name.value && option.dataset.phone === phone.value && option.dataset.address === address.value);
            saved.value = matching?.value || '';
            saved.addEventListener('change', () => {
                const option = saved.selectedOptions[0];
                name.value = option.dataset.name || '';
                phone.value = option.dataset.phone || '';
                address.value = option.dataset.address || '';
            });
        }
    }
    document.querySelectorAll('form[data-ui-submit]').forEach(form => {
        form.addEventListener('submit', () => {
            if (!form.checkValidity()) return;
            form.setAttribute('aria-busy', 'true');
            setTimeout(() => form.querySelectorAll('button[type=submit]:not(:disabled)').forEach(button => {
                button.dataset.uiLabel = button.textContent;
                button.textContent = 'Đang xử lý…';
                button.disabled = true;
            }), 0);
        });
    });
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('[data-ui-label]').forEach(button => {
            button.textContent = button.dataset.uiLabel;
            button.disabled = false;
            delete button.dataset.uiLabel;
        });
        document.querySelectorAll('form[aria-busy]').forEach(form => form.removeAttribute('aria-busy'));
    });
    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('dialog').forEach((dialog, index) => {
            const heading = dialog.querySelector('h2');
            if (heading && !dialog.hasAttribute('aria-labelledby')) {
                heading.id ||= 'dialog-title-' + index;
                dialog.setAttribute('aria-labelledby', heading.id);
            }
        });
        document.querySelectorAll('.tabs').forEach(tabs => {
            const buttons = [...tabs.querySelectorAll('.tabs__btn')];
            const sync = () => buttons.forEach(button => {
                const active = button.classList.contains('active');
                button.setAttribute('aria-selected', String(active));
                button.tabIndex = active ? 0 : -1;
            });
            buttons.forEach((button, index) => {
                button.addEventListener('click', sync);
                button.addEventListener('keydown', event => {
                    if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return;
                    event.preventDefault();
                    const next = event.key === 'Home' ? 0 : event.key === 'End' ? buttons.length - 1 : (index + (event.key === 'ArrowRight' ? 1 : -1) + buttons.length) % buttons.length;
                    buttons[next].click();
                    buttons[next].focus();
                });
            });
            sync();
        });
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') document.querySelectorAll('.nav-menu[open]').forEach(menu => menu.open = false);
    });
})();
