// wwwroot/js/site.js

// Hàm đọc văn bản (Text-to-Speech)
function speakText(text, lang = 'en-US') {
    if (!window.speechSynthesis) {
        console.warn("Trình duyệt không hỗ trợ đọc văn bản.");
        return;
    }
    // Hủy các lệnh đọc cũ đang chờ
    window.speechSynthesis.cancel();

    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = lang;
    utterance.rate = 0.9; // Tốc độ đọc hơi chậm một chút cho dễ nghe
    utterance.pitch = 1;

    window.speechSynthesis.speak(utterance);
}

// Tự động gắn sự kiện đọc cho các thẻ có class .speakable
$(document).ready(function () {
    $(document).on('click', '.btn-speak', function (e) {
        e.stopPropagation(); // Ngăn chặn lật thẻ nếu nút nằm trên thẻ
        let text = $(this).data('text');
        speakText(text);
    });
});