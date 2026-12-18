mergeInto(LibraryManager.library, {
    $NovelChoice: { input: null, answer: null, edited: false },

    NovelChoice_Open__deps: ['$NovelChoice'],
    NovelChoice_Open: function (placeholder, characterLimit) {
        var input = document.createElement('input');
        input.type = 'text';
        input.lang = 'ja';
        input.autocomplete = 'off';
        input.placeholder = UTF8ToString(placeholder);
        input.setAttribute('aria-label', '回答を入力');
        if (characterLimit > 0) input.maxLength = characterLimit;
        Object.assign(input.style, {
            position: 'fixed',
            zIndex: '10000',
            boxSizing: 'border-box',
            padding: '0 0.4em',
            fontFamily: 'system-ui, sans-serif',
            background: 'white',
            color: '#303030'
        });

        var composing = false;
        var justCommitted = false;
        input.addEventListener('compositionstart', function () { composing = true; });
        input.addEventListener('compositionend', function () {
            composing = false;
            justCommitted = true;
            setTimeout(function () { justCommitted = false; }, 0);
        });
        input.addEventListener('input', function () { NovelChoice.edited = true; });
        input.addEventListener('keydown', function (event) {
            event.stopPropagation();
            // 変換に使ったEnterは、回答の送信には使わない。
            if (event.key !== 'Enter' || composing || event.isComposing ||
                event.keyCode === 229 || justCommitted) return;
            event.preventDefault();
            if (!event.repeat) NovelChoice.answer = input.value;
        });
        input.addEventListener('keyup', function (event) { event.stopPropagation(); });

        NovelChoice.input = input;
        NovelChoice.answer = null;
        NovelChoice.edited = false;
        (document.fullscreenElement || document.body).appendChild(input);
    },

    NovelChoice_Position__deps: ['$NovelChoice'],
    NovelChoice_Position: function (left, top, width, height) {
        var input = NovelChoice.input;
        if (!input) return;
        var canvas = Module['canvas'].getBoundingClientRect();
        var boxHeight = height * canvas.height;
        input.style.left = canvas.left + left * canvas.width + 'px';
        input.style.top = canvas.top + top * canvas.height + 'px';
        input.style.width = width * canvas.width + 'px';
        input.style.height = boxHeight + 'px';
        input.style.fontSize = Math.max(16, Math.round(boxHeight * 0.55)) + 'px';
        if (!input.dataset.focused) {
            input.dataset.focused = 'true';
            input.focus({ preventScroll: true });
        }
    },

    NovelChoice_ConsumeEdit__deps: ['$NovelChoice'],
    NovelChoice_ConsumeEdit: function () {
        var edited = NovelChoice.edited;
        NovelChoice.edited = false;
        return edited;
    },

    NovelChoice_TakeAnswer__deps: ['$NovelChoice'],
    NovelChoice_TakeAnswer: function () {
        if (NovelChoice.answer === null) return 0;
        var answer = NovelChoice.answer;
        NovelChoice.answer = null;
        var size = lengthBytesUTF8(answer) + 1;
        var buffer = _malloc(size);
        stringToUTF8(answer, buffer, size);
        return buffer;
    },

    NovelChoice_Free: function (answer) { _free(answer); },

    NovelChoice_Close__deps: ['$NovelChoice'],
    NovelChoice_Close: function () {
        if (NovelChoice.input) NovelChoice.input.remove();
        NovelChoice.input = null;
        NovelChoice.answer = null;
        NovelChoice.edited = false;
        Module['canvas'].focus({ preventScroll: true });
    }
});
