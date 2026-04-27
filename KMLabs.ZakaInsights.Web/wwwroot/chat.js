window.scrollToBottom = function (element) {
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
};

window.chatStorage = {
    save: function (key, value) {
        try { sessionStorage.setItem(key, value); } catch { }
    },
    load: function (key) {
        try { return sessionStorage.getItem(key); } catch { return null; }
    },
    remove: function (key) {
        try { sessionStorage.removeItem(key); } catch { }
    }
};
