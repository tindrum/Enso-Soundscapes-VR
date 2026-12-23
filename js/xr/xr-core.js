/**
 * Enso Soundscapes — WebXR core
 * Tiny dependency-free math + WebGL2 renderer for floating UI panes.
 * Everything is drawn as textured quads (panes), flat-colored quads
 * (pointer rays, cursors) and lines (floor grid).
 *
 * Matrices are column-major Float32Array(16), same layout WebXR uses.
 */
(function () {
  'use strict';

  const M = {
    identity() {
      const m = new Float32Array(16);
      m[0] = m[5] = m[10] = m[15] = 1;
      return m;
    },

    multiply(a, b) {
      const o = new Float32Array(16);
      for (let c = 0; c < 4; c++) {
        for (let r = 0; r < 4; r++) {
          let s = 0;
          for (let k = 0; k < 4; k++) s += a[k * 4 + r] * b[c * 4 + k];
          o[c * 4 + r] = s;
        }
      }
      return o;
    },

    perspective(fovy, aspect, near, far) {
      const f = 1 / Math.tan(fovy / 2);
      const nf = 1 / (near - far);
      const m = new Float32Array(16);
      m[0] = f / aspect;
      m[5] = f;
      m[10] = (far + near) * nf;
      m[11] = -1;
      m[14] = 2 * far * near * nf;
      return m;
    },

    invert(m) {
      const inv = new Float32Array(16);
      inv[0] = m[5] * m[10] * m[15] - m[5] * m[11] * m[14] - m[9] * m[6] * m[15] + m[9] * m[7] * m[14] + m[13] * m[6] * m[11] - m[13] * m[7] * m[10];
      inv[4] = -m[4] * m[10] * m[15] + m[4] * m[11] * m[14] + m[8] * m[6] * m[15] - m[8] * m[7] * m[14] - m[12] * m[6] * m[11] + m[12] * m[7] * m[10];
      inv[8] = m[4] * m[9] * m[15] - m[4] * m[11] * m[13] - m[8] * m[5] * m[15] + m[8] * m[7] * m[13] + m[12] * m[5] * m[11] - m[12] * m[7] * m[9];
      inv[12] = -m[4] * m[9] * m[14] + m[4] * m[10] * m[13] + m[8] * m[5] * m[14] - m[8] * m[6] * m[13] - m[12] * m[5] * m[10] + m[12] * m[6] * m[9];
      inv[1] = -m[1] * m[10] * m[15] + m[1] * m[11] * m[14] + m[9] * m[2] * m[15] - m[9] * m[3] * m[14] - m[13] * m[2] * m[11] + m[13] * m[3] * m[10];
      inv[5] = m[0] * m[10] * m[15] - m[0] * m[11] * m[14] - m[8] * m[2] * m[15] + m[8] * m[3] * m[14] + m[12] * m[2] * m[11] - m[12] * m[3] * m[10];
      inv[9] = -m[0] * m[9] * m[15] + m[0] * m[11] * m[13] + m[8] * m[1] * m[15] - m[8] * m[3] * m[13] - m[12] * m[1] * m[11] + m[12] * m[3] * m[9];
      inv[13] = m[0] * m[9] * m[14] - m[0] * m[10] * m[13] - m[8] * m[1] * m[14] + m[8] * m[2] * m[13] + m[12] * m[1] * m[10] - m[12] * m[2] * m[9];
      inv[2] = m[1] * m[6] * m[15] - m[1] * m[7] * m[14] - m[5] * m[2] * m[15] + m[5] * m[3] * m[14] + m[13] * m[2] * m[7] - m[13] * m[3] * m[6];
      inv[6] = -m[0] * m[6] * m[15] + m[0] * m[7] * m[14] + m[4] * m[2] * m[15] - m[4] * m[3] * m[14] - m[12] * m[2] * m[7] + m[12] * m[3] * m[6];
      inv[10] = m[0] * m[5] * m[15] - m[0] * m[7] * m[13] - m[4] * m[1] * m[15] + m[4] * m[3] * m[13] + m[12] * m[1] * m[7] - m[12] * m[3] * m[5];
      inv[14] = -m[0] * m[5] * m[14] + m[0] * m[6] * m[13] + m[4] * m[1] * m[14] - m[4] * m[2] * m[13] - m[12] * m[1] * m[6] + m[12] * m[2] * m[5];
      inv[3] = -m[1] * m[6] * m[11] + m[1] * m[7] * m[10] + m[5] * m[2] * m[11] - m[5] * m[3] * m[10] - m[9] * m[2] * m[7] + m[9] * m[3] * m[6];
      inv[7] = m[0] * m[6] * m[11] - m[0] * m[7] * m[10] - m[4] * m[2] * m[11] + m[4] * m[3] * m[10] + m[8] * m[2] * m[7] - m[8] * m[3] * m[6];
      inv[11] = -m[0] * m[5] * m[11] + m[0] * m[7] * m[9] + m[4] * m[1] * m[11] - m[4] * m[3] * m[9] - m[8] * m[1] * m[7] + m[8] * m[3] * m[5];
      inv[15] = m[0] * m[5] * m[10] - m[0] * m[6] * m[9] - m[4] * m[1] * m[10] + m[4] * m[2] * m[9] + m[8] * m[1] * m[6] - m[8] * m[2] * m[5];
      let det = m[0] * inv[0] + m[1] * inv[4] + m[2] * inv[8] + m[3] * inv[12];
      if (!det) return M.identity();
      det = 1 / det;
      for (let i = 0; i < 16; i++) inv[i] *= det;
      return inv;
    },

    /** Model matrix for an upright quad: translate(x,y,z) * rotateY(yaw) * scale(w,h,1). */
    paneModel(x, y, z, yaw, w, h) {
      const c = Math.cos(yaw), s = Math.sin(yaw);
      return new Float32Array([c * w, 0, -s * w, 0, 0, h, 0, 0, s, 0, c, 0, x, y, z, 1]);
    },

    transformPoint(m, x, y, z) {
      const w = m[3] * x + m[7] * y + m[11] * z + m[15];
      return [
        (m[0] * x + m[4] * y + m[8] * z + m[12]) / w,
        (m[1] * x + m[5] * y + m[9] * z + m[13]) / w,
        (m[2] * x + m[6] * y + m[10] * z + m[14]) / w
      ];
    }
  };

  const V = {
    sub: (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]],
    add: (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]],
    scale: (a, s) => [a[0] * s, a[1] * s, a[2] * s],
    dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2],
    cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]],
    norm(a) {
      const l = Math.hypot(a[0], a[1], a[2]) || 1;
      return [a[0] / l, a[1] / l, a[2] / l];
    }
  };

  const TEX_VS = `#version 300 es
    in vec2 aPos;
    uniform mat4 uMVP;
    uniform vec2 uVRange; // visible texture rows (v0..v1), for collapsed panes
    out vec2 vUV;
    void main() {
      vUV = vec2(aPos.x + 0.5, mix(uVRange.x, uVRange.y, aPos.y + 0.5));
      gl_Position = uMVP * vec4(aPos, 0.0, 1.0);
    }`;
  const TEX_FS = `#version 300 es
    precision mediump float;
    in vec2 vUV;
    uniform sampler2D uTex;
    uniform float uOpacity;
    out vec4 outColor;
    void main() { outColor = texture(uTex, vUV) * uOpacity; }`;
  const COL_VS = `#version 300 es
    in vec3 aPos;
    uniform mat4 uMVP;
    void main() { gl_Position = uMVP * vec4(aPos, 1.0); }`;
  const COL_FS = `#version 300 es
    precision mediump float;
    uniform vec4 uColor;
    out vec4 outColor;
    void main() { outColor = vec4(uColor.rgb * uColor.a, uColor.a); }`;

  class Renderer {
    constructor(gl) {
      this.gl = gl;
      this.texProg = this.program(TEX_VS, TEX_FS);
      this.colProg = this.program(COL_VS, COL_FS);
      this.texLoc = {
        aPos: gl.getAttribLocation(this.texProg, 'aPos'),
        uMVP: gl.getUniformLocation(this.texProg, 'uMVP'),
        uTex: gl.getUniformLocation(this.texProg, 'uTex'),
        uOpacity: gl.getUniformLocation(this.texProg, 'uOpacity'),
        uVRange: gl.getUniformLocation(this.texProg, 'uVRange')
      };
      this.colLoc = {
        aPos: gl.getAttribLocation(this.colProg, 'aPos'),
        uMVP: gl.getUniformLocation(this.colProg, 'uMVP'),
        uColor: gl.getUniformLocation(this.colProg, 'uColor')
      };

      // Unit quad centered on the origin, two triangles.
      this.quad2 = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, this.quad2);
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-0.5, -0.5, 0.5, -0.5, 0.5, 0.5, -0.5, -0.5, 0.5, 0.5, -0.5, 0.5]), gl.STATIC_DRAW);
      this.quad3 = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, this.quad3);
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-0.5, -0.5, 0, 0.5, -0.5, 0, 0.5, 0.5, 0, -0.5, -0.5, 0, 0.5, 0.5, 0, -0.5, 0.5, 0]), gl.STATIC_DRAW);
      this.dyn = gl.createBuffer();
      this.aniso = gl.getExtension('EXT_texture_filter_anisotropic');

      this.gridVerts = (() => {
        const v = [];
        for (let i = -10; i <= 10; i++) {
          const p = i * 0.5;
          v.push(p, 0, -5, p, 0, 5, -5, 0, p, 5, 0, p);
        }
        return new Float32Array(v);
      })();
      this.grid = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, this.grid);
      gl.bufferData(gl.ARRAY_BUFFER, this.gridVerts, gl.STATIC_DRAW);
    }

    program(vsSrc, fsSrc) {
      const gl = this.gl;
      const compile = (type, src) => {
        const s = gl.createShader(type);
        gl.shaderSource(s, src);
        gl.compileShader(s);
        if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s));
        return s;
      };
      const p = gl.createProgram();
      gl.attachShader(p, compile(gl.VERTEX_SHADER, vsSrc));
      gl.attachShader(p, compile(gl.FRAGMENT_SHADER, fsSrc));
      gl.linkProgram(p);
      if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
      return p;
    }

    /** Upload a 2D canvas into a texture (creating it on first use). */
    uploadCanvas(tex, canvas) {
      const gl = this.gl;
      if (!tex) {
        tex = gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, tex);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
        if (this.aniso) gl.texParameterf(gl.TEXTURE_2D, this.aniso.TEXTURE_MAX_ANISOTROPY_EXT, 8);
      } else {
        gl.bindTexture(gl.TEXTURE_2D, tex);
      }
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
      gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, canvas);
      gl.generateMipmap(gl.TEXTURE_2D);
      return tex;
    }

    beginFrame(framebuffer, width, height, clear) {
      const gl = this.gl;
      gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer);
      gl.viewport(0, 0, width, height);
      gl.clearColor(clear[0], clear[1], clear[2], clear[3]);
      gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      gl.enable(gl.DEPTH_TEST);
      gl.enable(gl.BLEND);
      gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    }

    drawTexQuad(viewProj, model, tex, opacity = 1, v0 = 0, v1 = 1) {
      const gl = this.gl, L = this.texLoc;
      gl.useProgram(this.texProg);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.quad2);
      gl.enableVertexAttribArray(L.aPos);
      gl.vertexAttribPointer(L.aPos, 2, gl.FLOAT, false, 0, 0);
      gl.uniformMatrix4fv(L.uMVP, false, M.multiply(viewProj, model));
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.uniform1i(L.uTex, 0);
      gl.uniform1f(L.uOpacity, opacity);
      gl.uniform2f(L.uVRange, v0, v1);
      gl.drawArrays(gl.TRIANGLES, 0, 6);
    }

    drawColorQuad(viewProj, model, color) {
      const gl = this.gl, L = this.colLoc;
      gl.useProgram(this.colProg);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.quad3);
      gl.enableVertexAttribArray(L.aPos);
      gl.vertexAttribPointer(L.aPos, 3, gl.FLOAT, false, 0, 0);
      gl.uniformMatrix4fv(L.uMVP, false, M.multiply(viewProj, model));
      gl.uniform4fv(L.uColor, color);
      gl.drawArrays(gl.TRIANGLES, 0, 6);
    }

    drawTriangles(viewProj, verts, color) {
      const gl = this.gl, L = this.colLoc;
      gl.useProgram(this.colProg);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.dyn);
      gl.bufferData(gl.ARRAY_BUFFER, verts, gl.STREAM_DRAW);
      gl.enableVertexAttribArray(L.aPos);
      gl.vertexAttribPointer(L.aPos, 3, gl.FLOAT, false, 0, 0);
      gl.uniformMatrix4fv(L.uMVP, false, viewProj);
      gl.uniform4fv(L.uColor, color);
      gl.drawArrays(gl.TRIANGLES, 0, verts.length / 3);
    }

    drawGrid(viewProj, color) {
      const gl = this.gl, L = this.colLoc;
      gl.useProgram(this.colProg);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.grid);
      gl.enableVertexAttribArray(L.aPos);
      gl.vertexAttribPointer(L.aPos, 3, gl.FLOAT, false, 0, 0);
      gl.uniformMatrix4fv(L.uMVP, false, viewProj);
      gl.uniform4fv(L.uColor, color);
      gl.drawArrays(gl.LINES, 0, this.gridVerts.length / 3);
    }

    /** A pointer ray drawn as two crossed thin strips so it reads from any angle. */
    drawRay(viewProj, origin, end, width, color) {
      const d = V.norm(V.sub(end, origin));
      let a = V.cross(d, [0, 1, 0]);
      if (Math.hypot(a[0], a[1], a[2]) < 1e-3) a = [1, 0, 0];
      a = V.scale(V.norm(a), width / 2);
      const b = V.scale(V.norm(V.cross(d, a)), width / 2);
      const strip = (o) => {
        const p0 = V.add(origin, o), p1 = V.sub(origin, o), p2 = V.sub(end, o), p3 = V.add(end, o);
        return [...p0, ...p1, ...p2, ...p0, ...p2, ...p3];
      };
      this.drawTriangles(viewProj, new Float32Array([...strip(a), ...strip(b)]), color);
    }
  }

  window.EnsoXR = window.EnsoXR || {};
  Object.assign(window.EnsoXR, { M, V, Renderer });
})();
