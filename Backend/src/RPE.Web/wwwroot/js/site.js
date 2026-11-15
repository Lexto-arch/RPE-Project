// RPE - utilidades generales del sistema
(function () {
  "use strict";

  document.addEventListener("DOMContentLoaded", function () {
    // Alternar barra lateral (escritorio)
    document.querySelectorAll("[data-rpe-tool='alternar']").forEach(function (btn) {
      btn.addEventListener("click", function () {
        var pagina = document.getElementById("rpe-pagina");
        if (pagina) {
          pagina.classList.toggle("contraido");
          try { localStorage.setItem("rpe.barralateral", pagina.classList.contains("contraido") ? "1" : "0"); } catch (e) { }
        }
      });
    });

    // Abrir/cerrar barra lateral en móvil
    document.querySelectorAll("[data-rpe-tool='abrir']").forEach(function (btn) {
      btn.addEventListener("click", function () {
        var pagina = document.getElementById("rpe-pagina");
        if (pagina) { pagina.classList.add("movil-abierta"); }
      });
    });
    document.querySelectorAll("[data-rpe-tool='mascara']").forEach(function (el) {
      el.addEventListener("click", function () {
        var pagina = document.getElementById("rpe-pagina");
        if (pagina) { pagina.classList.remove("movil-abierta"); }
      });
    });

    // Restaurar estado de barra lateral
    try {
      if (localStorage.getItem("rpe.barralateral") === "1") {
        var pagina = document.getElementById("rpe-pagina");
        if (pagina) { pagina.classList.add("contraido"); }
      }
    } catch (e) { }

    // Marcar notificación como leída
    document.querySelectorAll("[data-rpe-notificacion]").forEach(function (el) {
      el.addEventListener("click", function () {
        var id = el.getAttribute("data-rpe-notificacion");
        if (id) {
          fetch("/Notificaciones/MarcarLeida/" + id, { method: "POST" });
        }
      });
    });

    // Auto-ocultar alertas después de 6 segundos
    document.querySelectorAll("[data-rpe-autoocultar]").forEach(function (alerta) {
      setTimeout(function () {
        alerta.classList.add("fade");
        setTimeout(function () { alerta.remove(); }, 400);
      }, 6000);
    });

    // Desplegables con submenú sencillo
    document.querySelectorAll("[data-rpe-consentir]").forEach(function (grupo) {
      var boton = grupo.querySelector(":scope > button, :scope > a");
      boton.addEventListener("click", function (e) {
        e.preventDefault();
        grupo.classList.toggle("abierto");
        var sub = grupo.querySelector(":scope > .rpe-submenu");
        if (sub) { sub.style.display = sub.style.display === "block" ? "none" : "block"; }
      });
    });

    // Confirmación genérica con modal de confirmación
    document.querySelectorAll("form[data-rpe-confirmar]").forEach(function (formulario) {
      formulario.addEventListener("submit", function (e) {
        var mensaje = formulario.getAttribute("data-rpe-confirmar") || "¿Desea continuar con esta operación?";
        if (!window.confirm(mensaje)) {
          e.preventDefault();
          e.stopPropagation();
        }
      });
    });
  });
})();