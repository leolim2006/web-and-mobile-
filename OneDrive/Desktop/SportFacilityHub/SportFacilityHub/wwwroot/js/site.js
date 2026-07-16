// ---- Light/dark theme toggle -------------------------------------------
// No full page rebuild needed: swapping the `data-theme` attribute flips
// every CSS variable in site.css instantly. Preference is remembered in a
// cookie so it survives across pages and future visits.
(function () {
    function getCookie(name) {
        const match = document.cookie.match(new RegExp('(^| )' + name + '=([^;]+)'));
        return match ? match[2] : null;
    }
    function setCookie(name, value, days) {
        const expires = new Date(Date.now() + days * 864e5).toUTCString();
        document.cookie = `${name}=${value}; expires=${expires}; path=/`;
    }

    const root = document.documentElement;
    const btn = document.getElementById('themeToggleBtn');
    const saved = getCookie('theme') || 'light';
    root.setAttribute('data-theme', saved);
    if (btn) btn.textContent = saved === 'dark' ? '☀️' : '🌙';

    if (btn) {
        btn.addEventListener('click', function () {
            const next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
            root.setAttribute('data-theme', next);
            setCookie('theme', next, 365);
            btn.textContent = next === 'dark' ? '☀️' : '🌙';
        });
    }
})();

// ---- Webcam profile-photo capture (Student > Profile) --------------------
// Additional feature: lets a student snap a profile picture with their
// webcam instead of only uploading a file, mirroring the desktop app's
// camera-based capture flow (id_scanner.py's CameraScanDialog).
function initWebcamCapture(videoId, canvasId, startBtnId, captureBtnId, fileInputId) {
    const video = document.getElementById(videoId);
    const canvas = document.getElementById(canvasId);
    const startBtn = document.getElementById(startBtnId);
    const captureBtn = document.getElementById(captureBtnId);
    const fileInput = document.getElementById(fileInputId);
    let stream = null;

    if (!video || !canvas || !startBtn || !captureBtn) return;

    startBtn.addEventListener('click', async function () {
        try {
            stream = await navigator.mediaDevices.getUserMedia({ video: true });
            video.srcObject = stream;
            video.style.display = 'block';
            captureBtn.disabled = false;
        } catch (err) {
            alert('Could not access the webcam: ' + err.message);
        }
    });

    captureBtn.addEventListener('click', function () {
        canvas.width = video.videoWidth;
        canvas.height = video.videoHeight;
        canvas.getContext('2d').drawImage(video, 0, 0);
        canvas.toBlob(function (blob) {
            const file = new File([blob], 'webcam-capture.jpg', { type: 'image/jpeg' });
            const dt = new DataTransfer();
            dt.items.add(file);
            fileInput.files = dt.files;
            document.getElementById('profilePhotoForm').submit();
        }, 'image/jpeg', 0.9);

        if (stream) stream.getTracks().forEach(t => t.stop());
    });
}
