// Mantenimiento: descarga de reportes, columnas elegidas y subida de evidencias.
// Las evidencias usan los mismos resguardos que las fotografías: token antiforgery, sesión y límites del servidor.

export async function download(fileName, streamRef) {
    const buffer = await streamRef.arrayBuffer();
    const url = URL.createObjectURL(new Blob([buffer], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 2000);
}

export function readColumns(key) {
    try { return JSON.parse(localStorage.getItem(key) || "null"); } catch { return null; }
}

export function saveColumns(key, columns) {
    try { localStorage.setItem(key, JSON.stringify(columns)); } catch { /* almacenamiento no disponible: solo esta sesión */ }
}

/** Tells the filter bar whether it has phone width (under 40rem), now and whenever it changes. */
export function watchCompact(element, callback) {
    let previous;
    const measure = () => {
        const root = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
        if (!element.isConnected || !element.clientWidth) return;
        const compact = element.getBoundingClientRect().width < 40 * root;
        if (compact === previous) return;
        previous = compact;
        callback.invokeMethodAsync("SetCompact", compact).catch(() => { });
    };
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    measure();
    return { dispose: () => observer.disconnect() };
}

const limit = 10 * 1024 * 1024;

async function kindOf(file) {
    const header = new Uint8Array(await file.slice(0, 8).arrayBuffer());
    if ([137, 80, 78, 71, 13, 10, 26, 10].every((value, index) => header[index] === value)) return "image";
    if (header[0] === 255 && header[1] === 216 && header[2] === 255) return "image";
    if (header[0] === 0x25 && header[1] === 0x50 && header[2] === 0x44 && header[3] === 0x46 && header[4] === 0x2d) return "pdf";
    return null;
}

/** Describes the chosen file so the page can show it and reject it before sending. */
export async function inspect(input) {
    const file = input?.files?.[0];
    if (!file) return null;
    const kind = await kindOf(file);
    let error = null;
    if (file.size === 0) error = "El archivo está vacío.";
    else if (file.size > limit) error = "El archivo supera el límite de 10 MB.";
    else if (file.name.length > 200) error = "El nombre del archivo supera los 200 caracteres.";
    else if (!kind) error = "Seleccione una fotografía JPEG o PNG, o un documento PDF.";
    return { name: file.name, size: file.size, kind, error };
}

export function clear(input) { if (input) input.value = ""; }

export async function upload(maintenanceId, input, requestId, stage, note) {
    const file = input?.files?.[0];
    if (!file) return { error: "Seleccione un archivo." };
    const base = `/api/maintenance/${maintenanceId}/attachments`;
    try {
        const tokenResponse = await fetch(base + "/token", { credentials: "same-origin", cache: "no-store" });
        if (!tokenResponse.ok || tokenResponse.redirected) return { error: "La sesión no está disponible. Recargue la página e inicie sesión." };
        const token = (await tokenResponse.json()).token;
        const headers = { RequestVerificationToken: token, "Content-Type": file.type || "application/octet-stream" };
        if (note) headers["X-Evidence-Note"] = encodeURIComponent(note);
        const query = new URLSearchParams({ request: requestId, stage, name: file.name });
        const response = await fetch(`${base}?${query}`, { method: "POST", credentials: "same-origin", cache: "no-store", headers, body: file });
        if (!response.ok || response.redirected) {
            let message = "No se confirmó la evidencia. Reintente el mismo archivo; no se sobrescribirá nada.";
            try { message = (await response.json()).error || message; } catch { }
            return { error: message };
        }
        const result = await response.json();
        return { id: result.id, alreadyExisted: result.alreadyExisted };
    } catch {
        return { error: "Se perdió la conexión al enviar la evidencia. Reintente el mismo archivo; no se duplicará." };
    }
}
