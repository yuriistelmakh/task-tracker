window.scrollToElement = function (element) {
    if (element && element.scrollIntoView) {
        element.scrollIntoView({ behavior: 'smooth', block: 'end' });
    }
};

window.scrollToBottom = function (containerId) {
    const container = document.getElementById(containerId);
    if (container) {
        container.scrollTop = container.scrollHeight;
    }
};
