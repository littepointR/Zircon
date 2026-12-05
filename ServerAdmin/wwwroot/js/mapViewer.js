window.zirconMapViewer = (function () {
    const state = {
        canvas: null,
        ctx: null,
        offscreen: null,
        dotNetRef: null,
        mapData: null,
        layers: {
            regions: true,
            safeZones: true,
            spawns: true,
            npcs: true,
            movements: true
        },
        activeRegionIndex: 0,
        editMode: false,
        zoom: 2,
        panX: 20,
        panY: 20,
        dragging: false,
        painting: false,
        lastX: 0,
        lastY: 0,
        regionLookup: new Map()
    };

    function decodeBase64Bytes(b64) {
        if (!b64) return new Uint8Array(0);
        const raw = atob(b64);
        const bytes = new Uint8Array(raw.length);
        for (let i = 0; i < raw.length; i++) {
            bytes[i] = raw.charCodeAt(i);
        }
        return bytes;
    }

    function buildOffscreen(data) {
        if (!data || !data.width || !data.height) {
            state.offscreen = null;
            return;
        }
        const off = document.createElement('canvas');
        off.width = data.width;
        off.height = data.height;
        const octx = off.getContext('2d');
        const img = octx.createImageData(data.width, data.height);
        const buf = img.data;
        const packed = decodeBase64Bytes(data.walkableBitsetBase64);

        const total = data.width * data.height;
        for (let i = 0; i < total; i++) {
            const p = i * 4;
            const walkable = packed.length > (i >> 3) && ((packed[i >> 3] & (1 << (i & 7))) !== 0);
            if (walkable) {
                buf[p] = 43;
                buf[p + 1] = 63;
                buf[p + 2] = 84;
                buf[p + 3] = 255;
            } else {
                buf[p] = 10;
                buf[p + 1] = 15;
                buf[p + 2] = 22;
                buf[p + 3] = 255;
            }
        }
        octx.putImageData(img, 0, 0);
        state.offscreen = off;
    }

    function fitToViewport() {
        if (!state.canvas || !state.mapData || !state.mapData.width || !state.mapData.height) return;
        const rect = state.canvas.getBoundingClientRect();
        const scaleX = (rect.width - 40) / state.mapData.width;
        const scaleY = (rect.height - 40) / state.mapData.height;
        state.zoom = Math.max(0.25, Math.min(12, Math.min(scaleX, scaleY)));
        state.panX = Math.max(10, (rect.width - state.mapData.width * state.zoom) / 2);
        state.panY = Math.max(10, (rect.height - state.mapData.height * state.zoom) / 2);
    }

    function rebuildRegionLookup() {
        state.regionLookup.clear();
        if (!state.mapData) return;
        for (const r of (state.mapData.regions || [])) {
            state.regionLookup.set(r.index, r);
        }
    }

    function render() {
        const canvas = state.canvas;
        if (!canvas) return;
        const rect = canvas.getBoundingClientRect();
        if (canvas.width !== Math.floor(rect.width) || canvas.height !== Math.floor(rect.height)) {
            canvas.width = Math.max(1, Math.floor(rect.width));
            canvas.height = Math.max(1, Math.floor(rect.height));
        }

        const ctx = canvas.getContext('2d');
        state.ctx = ctx;
        ctx.fillStyle = '#06090d';
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        const data = state.mapData;
        if (!data || !data.width || !data.height) return;

        ctx.save();
        ctx.translate(state.panX, state.panY);
        ctx.scale(state.zoom, state.zoom);
        ctx.imageSmoothingEnabled = false;

        if (state.offscreen) {
            ctx.drawImage(state.offscreen, 0, 0);
        }

        if (state.layers.regions) {
            for (const reg of (data.regions || [])) {
                const isSelected = reg.index === state.activeRegionIndex;
                ctx.fillStyle = isSelected ? 'rgba(245, 158, 11, 0.70)' : 'rgba(56, 189, 248, 0.28)';
                for (const pt of (reg.points || [])) {
                    ctx.fillRect(pt.x, pt.y, 1, 1);
                }
            }
        }

        if (state.layers.safeZones) {
            ctx.fillStyle = 'rgba(16, 185, 129, 0.35)';
            for (const sz of (data.safeZones || [])) {
                for (const pt of (sz.points || [])) {
                    ctx.fillRect(pt.x, pt.y, 1, 1);
                }
            }
        }

        const markerSize = Math.max(1.5, 4 / state.zoom);

        if (state.layers.movements) {
            ctx.fillStyle = '#f59e0b';
            for (const mv of (data.movements || [])) {
                ctx.fillRect(mv.x - markerSize / 2, mv.y - markerSize / 2, markerSize, markerSize);
            }
        }

        if (state.layers.spawns) {
            ctx.fillStyle = '#ef4444';
            for (const sp of (data.spawns || [])) {
                ctx.beginPath();
                ctx.arc(sp.x + 0.5, sp.y + 0.5, markerSize * 0.65, 0, Math.PI * 2);
                ctx.fill();
            }
        }

        if (state.layers.npcs) {
            ctx.fillStyle = '#22d3ee';
            for (const npc of (data.npcs || [])) {
                ctx.fillRect(npc.x - markerSize / 2, npc.y - markerSize / 2, markerSize, markerSize);
            }
        }

        ctx.strokeStyle = 'rgba(255,255,255,0.18)';
        ctx.lineWidth = Math.max(0.25, 1 / state.zoom);
        ctx.strokeRect(0, 0, data.width, data.height);
        ctx.restore();
    }

    function clientToTile(clientX, clientY) {
        if (!state.canvas) return null;
        const rect = state.canvas.getBoundingClientRect();
        const sx = clientX - rect.left;
        const sy = clientY - rect.top;
        const tx = Math.floor((sx - state.panX) / state.zoom);
        const ty = Math.floor((sy - state.panY) / state.zoom);
        return { x: tx, y: ty };
    }

    function bindEvents(canvas) {
        if (canvas._zirconBound) return;
        canvas._zirconBound = true;

        canvas.addEventListener('contextmenu', e => e.preventDefault());

        canvas.addEventListener('wheel', e => {
            e.preventDefault();
            const factor = e.deltaY < 0 ? 1.18 : 1 / 1.18;
            const rect = canvas.getBoundingClientRect();
            const mx = e.clientX - rect.left;
            const my = e.clientY - rect.top;
            const newZoom = Math.max(0.2, Math.min(28, state.zoom * factor));
            state.panX = mx - (mx - state.panX) * (newZoom / state.zoom);
            state.panY = my - (my - state.panY) * (newZoom / state.zoom);
            state.zoom = newZoom;
            render();
        }, { passive: false });

        canvas.addEventListener('mousedown', e => {
            if (state.editMode && state.activeRegionIndex > 0 && (e.button === 0 || e.button === 2)) {
                state.painting = true;
                const pt = clientToTile(e.clientX, e.clientY);
                if (pt && state.dotNetRef) {
                    state.dotNetRef.invokeMethodAsync('OnCanvasCellAction', pt.x, pt.y, e.button === 2);
                }
                return;
            }
            state.dragging = true;
            state.lastX = e.clientX;
            state.lastY = e.clientY;
        });

        window.addEventListener('mousemove', e => {
            if (!state.canvas) return;
            const pt = clientToTile(e.clientX, e.clientY);
            if (pt && state.dotNetRef && state.mapData && pt.x >= 0 && pt.y >= 0 && pt.x < state.mapData.width && pt.y < state.mapData.height) {
                if (state.painting && state.editMode && state.activeRegionIndex > 0) {
                    state.dotNetRef.invokeMethodAsync('OnCanvasCellAction', pt.x, pt.y, (e.buttons & 2) === 2);
                }
            }
            if (state.dragging) {
                state.panX += e.clientX - state.lastX;
                state.panY += e.clientY - state.lastY;
                state.lastX = e.clientX;
                state.lastY = e.clientY;
                render();
            }
        });

        window.addEventListener('mouseup', () => {
            state.dragging = false;
            state.painting = false;
        });

        canvas.addEventListener('click', e => {
            if (state.editMode) return;
            const pt = clientToTile(e.clientX, e.clientY);
            if (pt && state.dotNetRef) {
                state.dotNetRef.invokeMethodAsync('OnCanvasInspect', pt.x, pt.y);
            }
        });
    }

    return {
        init: function (canvasId, dotNetRef, mapData, layers, activeRegionIndex, editMode) {
            state.canvas = document.getElementById(canvasId);
            state.dotNetRef = dotNetRef;
            state.mapData = mapData;
            state.layers = layers || state.layers;
            state.activeRegionIndex = activeRegionIndex || 0;
            state.editMode = !!editMode;

            if (state.canvas) {
                bindEvents(state.canvas);
                buildOffscreen(mapData);
                rebuildRegionLookup();
                fitToViewport();
                render();
            }
        },
        updateState: function (mapData, layers, activeRegionIndex, editMode) {
            const changedMap = mapData && (!state.mapData || mapData.mapIndex !== state.mapData.mapIndex);
            if (mapData) {
                state.mapData = mapData;
                rebuildRegionLookup();
                if (changedMap) {
                    buildOffscreen(mapData);
                    fitToViewport();
                }
            }
            if (layers) state.layers = layers;
            state.activeRegionIndex = activeRegionIndex || 0;
            state.editMode = !!editMode;
            render();
        },
        resetView: function () {
            fitToViewport();
            render();
        },
        zoomBy: function (factor) {
            state.zoom = Math.max(0.2, Math.min(28, state.zoom * factor));
            render();
        }
    };
})();
