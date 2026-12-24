// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(() => {
    document.documentElement.classList.add('has-ui-js');
    document.querySelectorAll('input[type="tel"][inputmode="numeric"]').forEach(phone => {
        phone.addEventListener('input', () => {
            if (/\D/.test(phone.value)) {
                const caret = phone.value.slice(0, phone.selectionStart).replace(/\D/g, '').length;
                phone.value = phone.value.replace(/\D/g, '');
                phone.setSelectionRange(caret, caret);
            }
        });
    });
    document.querySelectorAll('[data-catalog-submit]').forEach(control => {
        control.addEventListener('change', () => control.form.requestSubmit());
    });
    const carousel = document.querySelector('[data-carousel]');
    if (carousel) {
        const slides = [...carousel.querySelectorAll('[data-carousel-slide]')];
        const pages = [...carousel.querySelectorAll('[data-carousel-page]')];
        const controls = carousel.querySelector('[data-carousel-controls]');
        const toggle = carousel.querySelector('[data-carousel-toggle]');
        const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
        let playing = !reducedMotion.matches;
        let hovering = false;
        let current = 0;
        let timer;

        function showSlide(index) {
            current = index;
            slides.forEach((slide, i) => slide.classList.toggle('is-active', i === current));
            pages.forEach((button, i) => button.setAttribute('aria-pressed', String(i === current)));
        }

        function schedule() {
            window.clearTimeout(timer);
            toggle.textContent = playing ? 'Tạm dừng' : 'Tự chuyển ảnh';
            if (playing && !hovering && !document.hidden) {
                timer = window.setTimeout(() => {
                    showSlide((current + 1) % slides.length);
                    schedule();
                }, 5000);
            }
        }

        pages.forEach((button, i) => button.addEventListener('click', () => {
            showSlide(i);
            playing = false;
            schedule();
        }));
        toggle.addEventListener('click', () => {
            playing = !playing;
            schedule();
        });
        carousel.addEventListener('focusin', event => {
            if (!carousel.contains(event.relatedTarget) && (event.target !== toggle || toggle.matches(':focus-visible'))) {
                playing = false;
                schedule();
            }
        });
        carousel.addEventListener('pointerenter', event => {
            if (event.pointerType === 'mouse') {
                hovering = true;
                schedule();
            }
        });
        carousel.addEventListener('pointerleave', () => {
            hovering = false;
            schedule();
        });
        reducedMotion.addEventListener('change', event => {
            if (event.matches) playing = false;
            schedule();
        });
        document.addEventListener('visibilitychange', schedule);
        controls.hidden = false;
        schedule();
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
    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            window.location.reload();
            return;
        }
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
