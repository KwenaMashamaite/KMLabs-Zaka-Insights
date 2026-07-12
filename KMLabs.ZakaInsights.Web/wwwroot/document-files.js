window.zakaDocuments = {
    urls: {},
    show: function (elementId, bytes, contentType) {
        this.release(elementId);
        const url = URL.createObjectURL(new Blob([new Uint8Array(bytes)], { type: contentType }));
        this.urls[elementId] = url;
        document.getElementById(elementId).src = url;
    },
    download: function (bytes, contentType, fileName) {
        const url = URL.createObjectURL(new Blob([new Uint8Array(bytes)], { type: contentType }));
        const link = document.createElement('a');
        link.href = url; link.download = fileName; link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    release: function (elementId) {
        if (this.urls[elementId]) { URL.revokeObjectURL(this.urls[elementId]); delete this.urls[elementId]; }
    }
};
