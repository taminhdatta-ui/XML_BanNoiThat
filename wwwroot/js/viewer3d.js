// ==================== TRÌNH XEM SẢN PHẨM 3D (THREE.JS + GLTFLoader + OrbitControls) ====================
window.NPFViewer3D = (function () {
    let scene, camera, renderer, controls, currentModel, animId;
    let is3DActive = false;
    let isInitialized = false;
    let autoRotate = true;

    function init(modelUrl) {
        const container = document.getElementById("viewer3d-canvas-wrap");
        const statusEl = document.getElementById("viewer3d-status");
        if (!container) return;

        if (!modelUrl) {
            if (statusEl) statusEl.textContent = "Sản phẩm này chưa có mô hình 3D.";
            return;
        }

        if (typeof THREE === "undefined" || typeof THREE.GLTFLoader === "undefined") {
            if (statusEl) statusEl.textContent = "Không nạp được thư viện Three.js.";
            return;
        }

        if (isInitialized) return;
        isInitialized = true;

        const w = container.clientWidth || 560;
        const h = container.clientHeight || 420;

        scene = new THREE.Scene();
        scene.background = new THREE.Color(0xf3efe6);

        camera = new THREE.PerspectiveCamera(45, w / h, 0.1, 100);
        camera.position.set(2.4, 1.8, 2.8);

        renderer = new THREE.WebGLRenderer({ antialias: true });
        renderer.setSize(w, h);
        renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
        renderer.outputEncoding = THREE.sRGBEncoding;
        renderer.toneMapping = THREE.ACESFilmicToneMapping;
        renderer.toneMappingExposure = 1.15;
        renderer.shadowMap.enabled = true;
        container.appendChild(renderer.domElement);

        controls = new THREE.OrbitControls(camera, renderer.domElement);
        controls.enableDamping = true;
        controls.dampingFactor = 0.06;
        controls.enablePan = true;
        controls.minDistance = 0.7;
        controls.maxDistance = 8.5;
        controls.autoRotate = autoRotate;
        controls.autoRotateSpeed = 1.2;

        // Ánh sáng studio PBR đa hướng cho mô hình nội thất 3D thật
        const ambient = new THREE.AmbientLight(0xffffff, 0.55);
        scene.add(ambient);

        const hemi = new THREE.HemisphereLight(0xfffaf0, 0xb08968, 1.05);
        scene.add(hemi);

        const dirLight = new THREE.DirectionalLight(0xffffff, 1.35);
        dirLight.position.set(4, 6, 4);
        dirLight.castShadow = true;
        scene.add(dirLight);

        const fillLight = new THREE.DirectionalLight(0xfff5e4, 0.7);
        fillLight.position.set(-4, 3, -3);
        scene.add(fillLight);

        const rimLight = new THREE.DirectionalLight(0xe6f4ea, 0.45);
        rimLight.position.set(0, 4, -5);
        scene.add(rimLight);

        // Mặt sàn tham chiếu nhẹ
        const grid = new THREE.GridHelper(6, 16, 0xc7bfb2, 0xe2dbd0);
        scene.add(grid);

        if (statusEl) statusEl.textContent = "Đang tải mô hình 3D...";
        const loader = new THREE.GLTFLoader();
        loader.load(
            modelUrl,
            function (gltf) {
                currentModel = gltf.scene;
                // Căn giữa & chuẩn hóa kích thước
                const box = new THREE.Box3().setFromObject(currentModel);
                const size = box.getSize(new THREE.Vector3());
                const center = box.getCenter(new THREE.Vector3());
                const maxDim = Math.max(size.x, size.y, size.z) || 1;
                const scale = 2.0 / maxDim;
                currentModel.scale.setScalar(scale);

                currentModel.position.x = -center.x * scale;
                currentModel.position.z = -center.z * scale;
                currentModel.position.y = -box.min.y * scale;

                scene.add(currentModel);
                controls.target.set(0, (size.y * scale) / 2.2, 0);
                controls.update();

                if (statusEl) statusEl.textContent = "Đang hiển thị mô hình 3D";
            },
            undefined,
            function (err) {
                if (statusEl) statusEl.textContent = "Không tải được file mô hình 3D (" + modelUrl + ").";
                console.error("GLTFLoader error:", err);
            }
        );

        window.addEventListener("resize", onResize);
        animate();
    }

    function onResize() {
        const container = document.getElementById("viewer3d-canvas-wrap");
        if (!container || !renderer || !camera || !is3DActive) return;
        const w = container.clientWidth || 560;
        const h = container.clientHeight || 420;
        camera.aspect = w / h;
        camera.updateProjectionMatrix();
        renderer.setSize(w, h);
    }

    function animate() {
        animId = requestAnimationFrame(animate);
        if (is3DActive && controls && renderer && scene && camera) {
            controls.update();
            renderer.render(scene, camera);
        }
    }

    function toggle(modelUrl) {
        const imgEl = document.getElementById("product-2d-image");
        const canvasWrap = document.getElementById("viewer3d-canvas-wrap");
        const btn = document.getElementById("btnToggle3D");
        const extraBtns = document.getElementById("viewer3d-controls");
        const missingBox = document.getElementById("viewer3d-missing");

        if (!modelUrl) {
            if (missingBox) missingBox.style.display = "block";
            return;
        }

        is3DActive = !is3DActive;
        if (is3DActive) {
            if (imgEl) imgEl.style.display = "none";
            if (canvasWrap) canvasWrap.style.display = "block";
            if (extraBtns) extraBtns.style.display = "flex";
            if (btn) btn.textContent = "Quay lại ảnh 2D";
            init(modelUrl);
            onResize();
        } else {
            if (imgEl) imgEl.style.display = "block";
            if (canvasWrap) canvasWrap.style.display = "none";
            if (extraBtns) extraBtns.style.display = "none";
            if (btn) btn.textContent = "Xem mô hình 3D";
        }
    }

    function resetCamera() {
        if (!camera || !controls) return;
        camera.position.set(2.4, 1.8, 2.8);
        controls.update();
    }

    function toggleAutoRotate() {
        autoRotate = !autoRotate;
        if (controls) controls.autoRotate = autoRotate;
    }

    return { toggle, resetCamera, toggleAutoRotate };
})();
