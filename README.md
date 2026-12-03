# Micromuseo del Espacio (Realidad Virtual)

Proyecto individual de Realidad Virtual y Aumentada. Micromuseo inmersivo de astronomía con tres objetos (cohete, Saturno y el Sol), en dos versiones para Meta Quest 2: una app en Unity y una experiencia web con A-Frame/WebXR.

**Autor:** Paulina González Pastrana · **Entrega:** 3 de diciembre de 2026

## Enlace
- Experiencia web (HTTPS): https://paupastrana.github.io/micromuseo/web/
  
## Estructura
- `Unity/`: proyecto editable (Assets, Packages, ProjectSettings) y APK en `Unity/Builds/museo.apk`
- `Web/`: `index.html` y `assets/modelos/` (modelos GLB)

## Versiones y herramientas
- Unity 6.3 LTS (6000.3.29f1), OpenXR, XR Interaction Toolkit 3.3.2, URP
- A-Frame 1.5.0 (WebXR)
- Dispositivo: Meta Quest 2

## Controles
Apuntar con el control y presionar el gatillo sobre cada objeto. Empieza con el cohete al frente y gira para encontrar el planeta y el Sol. Botones: silenciar sonido y reiniciar recorrido.

## Cómo ejecutar
- **Web:** abrir la URL en el navegador del Quest 2, pulsar «Iniciar experiencia» y luego el ícono de lentes para entrar en VR.
- **Unity:** instalar `museocon_modelos.apk` en el Quest 2 (modo desarrollador activo), con Build And Run desde Unity o SideQuest. Se abre desde Biblioteca → Fuentes desconocidas.

## Créditos y uso de IA
- Código de ambas versiones revisado por Claude.
- Modelos de prueba creados por Claude.
- Datos astronómicos de las fichas.
