import { dotnet } from "./_framework/dotnet.js";
import * as bridge from "./_content/CushtyUI.Web.BrowserWasm/browserwasm-bridge.mjs";

// CushtyUI's script passes a finger on as a mouse, which can't scroll by dragging. This gives the app the first finger
// as a touch, before that script hears of it.
function passTouches(canvas, host) {
    let finger = null;
    const steps = { pointerdown: 0, pointermove: 1, pointerup: 2, pointercancel: 3 };
    for (const [name, step] of Object.entries(steps)) {
        window.addEventListener(name, (e) => {
            if (e.pointerType !== "touch" || e.target !== canvas) {
                return;
            }
            e.stopImmediatePropagation();
            e.preventDefault(); // no mouse events after it, which would take the focus from a text field
            if (step === 0 && finger === null) {
                finger = e.pointerId;
            }
            if (e.pointerId === finger) {
                const box = canvas.getBoundingClientRect();
                host.OnTouch(step, e.clientX - box.left, e.clientY - box.top);
                finger = step < 2 ? finger : null;
            }
        }, { capture: true });
    }
}

const status = document.getElementById("status");
try {
    const { setModuleImports, getAssemblyExports, runMain } = await dotnet.create();
    setModuleImports("cushtyui-browserwasm", bridge);
    const host = (await getAssemblyExports("CushtyApps")).CushtyUI.Web.BrowserWasm.BrowserWasmHost;

    await runMain(); // the app's own file, whose CushtyApp.Run says what to show
    const canvas = document.getElementById("app");
    passTouches(canvas, host);
    await bridge.mountCanvas(canvas, host);
    requestAnimationFrame(() => status.remove());
} catch (error) {
    status.textContent = `The app didn't start: ${error.message ?? error}`;
    throw error;
}
