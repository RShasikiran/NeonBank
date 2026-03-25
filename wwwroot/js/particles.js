/**
 * NeonBank Particle Background
 * Place this file at: wwwroot/js/particles.js
 *
 * Usage: call NeonParticles.init('canvasId', options) after DOM ready.
 * Options:
 *   count        {number}  Number of particles (default 200)
 *   background   {string}  Canvas bg color (default 'transparent')
 *   glow         {boolean} Enable shadowBlur glow (default true)
 *   repelRadius  {number}  Mouse repel radius in px (default 100)
 *   repelForce   {number}  How hard particles push away (default 5)
 */

const NeonParticles = (() => {

    function init(canvasId, opts = {}) {

        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        const ctx = canvas.getContext('2d');

        // ── Config ───────────────────────────────────────────
        const cfg = {
            count:       opts.count       ?? 200,
            background:  opts.background  ?? 'transparent',
            glow:        opts.glow        ?? true,
            repelRadius: opts.repelRadius ?? 100,
            repelForce:  opts.repelForce  ?? 5,
            colors:      opts.colors      ?? [
                '#4285F4',  // Google blue
                '#1a56c4',  // dark blue
                '#002d72',  // NeonBank navy
                '#6aa3f8',  // light blue
                '#b2945e',  // NeonBank gold
                '#EA4335',  // red accent
            ],
        };

        let W, H;
        let mouse = { x: -9999, y: -9999 };
        let particles = [];
        let raf;

        // ── Resize ───────────────────────────────────────────
        function resize() {
            W = canvas.width  = canvas.offsetWidth  || window.innerWidth;
            H = canvas.height = canvas.offsetHeight || window.innerHeight;
        }

        // ── Particle ─────────────────────────────────────────
        class Particle {
            constructor(initialSpread) {
                this.reset(initialSpread);
            }

            reset(spread) {
                // Position
                this.x  = Math.random() * W;
                this.y  = spread ? Math.random() * H : H + 10;

                // Base velocity — slow upward drift + random horizontal
                this.baseVx = (Math.random() - 0.5) * 0.4;
                this.baseVy = -(Math.random() * 0.5 + 0.15);

                // Current velocity (physics layer on top of base)
                this.vx = this.baseVx;
                this.vy = this.baseVy;

                // Size — small rectangular dots, 2–5px like Antigravity
                this.w = Math.random() * 3 + 2;
                this.h = Math.random() * 2 + 1.5;

                // Rotation
                this.angle = Math.random() * Math.PI * 2;
                this.spin  = (Math.random() - 0.5) * 0.012;

                // Opacity — subtle, not loud
                this.alpha    = Math.random() * 0.5 + 0.2;
                this.maxAlpha = this.alpha;

                // Color
                this.color = cfg.colors[
                    Math.floor(Math.random() * cfg.colors.length)
                ];
            }

            update() {
                // Mouse repulsion
                const dx   = this.x - mouse.x;
                const dy   = this.y - mouse.y;
                const dist = Math.sqrt(dx * dx + dy * dy);

                if (dist < cfg.repelRadius && dist > 0) {
                    // Strength falls off with distance (smooth easing)
                    const strength = (cfg.repelRadius - dist) / cfg.repelRadius;
                    const ease     = strength * strength; // quadratic ease
                    const pushX    = (dx / dist) * ease * cfg.repelForce;
                    const pushY    = (dy / dist) * ease * cfg.repelForce;

                    // Add repel impulse on top of base velocity
                    this.vx += pushX * 0.08;
                    this.vy += pushY * 0.08;
                }

                // Ease back to base velocity (spring/damping)
                this.vx += (this.baseVx - this.vx) * 0.04;
                this.vy += (this.baseVy - this.vy) * 0.04;

                // Move
                this.x     += this.vx;
                this.y     += this.vy;
                this.angle += this.spin;

                // Wrap horizontally
                if (this.x < -10) this.x = W + 10;
                if (this.x > W + 10) this.x = -10;

                // Recycle from bottom when off top
                if (this.y < -10) this.reset(false);
            }

            draw() {
                ctx.save();
                ctx.globalAlpha = this.alpha;
                ctx.fillStyle   = this.color;

                // Glow effect
                if (cfg.glow) {
                    ctx.shadowColor = this.color;
                    ctx.shadowBlur  = 4;
                }

                ctx.translate(this.x, this.y);
                ctx.rotate(this.angle);
                ctx.fillRect(
                    -this.w / 2,
                    -this.h / 2,
                    this.w,
                    this.h
                );

                ctx.restore();
            }
        }

        // ── Build particle pool ───────────────────────────────
        function buildParticles() {
            particles = [];
            for (let i = 0; i < cfg.count; i++) {
                particles.push(new Particle(true)); // true = spread across screen on load
            }
        }

        // ── Main loop ─────────────────────────────────────────
        function loop() {
            ctx.clearRect(0, 0, W, H);

            if (cfg.background !== 'transparent') {
                ctx.fillStyle = cfg.background;
                ctx.fillRect(0, 0, W, H);
            }

            particles.forEach(p => {
                p.update();
                p.draw();
            });

            raf = requestAnimationFrame(loop);
        }

        // ── Mouse tracking ────────────────────────────────────
        function onMouseMove(e) {
            const rect = canvas.getBoundingClientRect();
            mouse.x = e.clientX - rect.left;
            mouse.y = e.clientY - rect.top;
        }
        function onMouseLeave() {
            mouse.x = -9999;
            mouse.y = -9999;
        }

        // ── Start ─────────────────────────────────────────────
        function start() {
            resize();
            buildParticles();
            loop();

            window.addEventListener('resize', () => {
                resize();
                buildParticles();
            });
            document.addEventListener('mousemove', onMouseMove);
            document.addEventListener('mouseleave', onMouseLeave);
        }

        // ── Destroy (optional cleanup) ────────────────────────
        function destroy() {
            cancelAnimationFrame(raf);
            document.removeEventListener('mousemove', onMouseMove);
            document.removeEventListener('mouseleave', onMouseLeave);
        }

        start();

        return { destroy };
    }

    return { init };
})();
