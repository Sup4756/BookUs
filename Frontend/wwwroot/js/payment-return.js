(() => {
    const panel = document.querySelector('[data-payment-poll]');
    if (!panel) return;
    const button = panel.querySelector('[data-check-payment]');
    const message = panel.querySelector('[data-poll-message]');
    const deadline = Date.now() + 35000;
    const maxRequests = 6;
    let requests = 0, timer, busy = false, stopped = false;
    const stop = text => {
        stopped = true;
        clearTimeout(timer);
        button.disabled = true;
        message.textContent = text;
    };
    const check = async () => {
        if (busy || stopped) return;
        clearTimeout(timer);
        if (requests >= maxRequests || Date.now() >= deadline) {
            stop('Chưa có kết quả mới. Bạn có thể xem chi tiết đơn hàng để theo dõi tiếp.');
            return;
        }
        busy = true;
        button.disabled = true;
        requests++;
        const controller = new AbortController();
        const timeout = setTimeout(() => controller.abort(), Math.min(5000, deadline - Date.now()));
        try {
            const response = await fetch(panel.dataset.url, { credentials: 'same-origin', cache: 'no-store', signal: controller.signal, headers: { 'Accept': 'application/json' } });
            if (!response.ok || response.redirected || !response.headers.get('content-type')?.includes('application/json')) throw new Error('unavailable');
            const result = await response.json();
            if (result.state === 'unavailable') {
                stop('Hiện chưa tải được kết quả. Bạn có thể mở lại đơn hàng sau ít phút.');
            } else if (result.state !== panel.dataset.state || String(result.canRetry) !== panel.dataset.canRetry) {
                stopped = true;
                window.location.reload();
            } else if (requests >= maxRequests || Date.now() >= deadline) {
                stop('Chưa có kết quả mới. Bạn có thể xem chi tiết đơn hàng để theo dõi tiếp.');
            } else {
                message.textContent = 'BookUs đang chờ kết quả thanh toán. Vui lòng chưa thanh toán lại.';
                timer = setTimeout(check, 5000);
            }
        } catch {
            stop('Kết nối đang gián đoạn hoặc phiên đăng nhập đã hết hạn. Vui lòng mở lại đơn hàng để kiểm tra.');
        } finally {
            clearTimeout(timeout);
            busy = false;
            if (!stopped) button.disabled = false;
        }
    };
    button.addEventListener('click', check);
    window.addEventListener('pagehide', () => { stopped = true; clearTimeout(timer); });
    timer = setTimeout(check, 5000);
})();
