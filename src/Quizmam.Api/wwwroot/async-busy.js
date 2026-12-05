(function (root, factory) {
    const helpers = factory();

    if (typeof module === 'object' && module.exports) {
        module.exports = helpers;
    } else {
        Object.assign(root, helpers);
    }
})(globalThis, function () {
    function createBusyTracker(options = {}) {
        const onCountChange = typeof options.onCountChange === 'function' ? options.onCountChange : () => { };
        const activeKeys = new Set();

        function isBusy(key) {
            return activeKeys.has(key);
        }

        function getPendingCount() {
            return activeKeys.size;
        }

        async function runExclusive(key, task) {
            if (activeKeys.has(key)) {
                return undefined;
            }

            activeKeys.add(key);
            onCountChange(activeKeys.size);
            try {
                return await task();
            } finally {
                activeKeys.delete(key);
                onCountChange(activeKeys.size);
            }
        }

        return { isBusy, getPendingCount, runExclusive };
    }

    return { createBusyTracker };
});