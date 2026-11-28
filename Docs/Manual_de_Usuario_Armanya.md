# MANUAL DE USUARIO — ARMANYA: FRACTURED DIMENSIONS

**Institución:** Universidad Tecnológica de Querétaro (UTEQ)  
**Materia:** Creación de Videojuegos  
**Docente:** Gerardo Ramírez Villarreal  
**Integrantes:** Bahena Sánchez Ana Isabel · Gómez Castañón José Ángel · Vilchis Márquez Sergio Alexis  
**Plataforma:** WebGL (Navegador Web) / Windows PC (64-bit)  
**Género:** Acción-Aventura 2D de Plataformas y Misterio Narrativo  

---

## 1. Introducción e Historia

Armanya es un planeta al borde del colapso debido a la apatía colectiva ante tres grandes crisis: **sequías devastadoras**, **vandalismo urbano** y una **invasión alienígena**. Cuatro jóvenes amigos —**Angus**, **Anya**, **Aleek** y **Ankea**— ocultan sus poderes secretos por miedo al rechazo social.

Cuando una fuerza extraterrestre ataca y aparentemente abduce a Ankea, una onda de choque fractura la realidad y separa a los tres amigos en dimensiones distintas. Deberás dominar sus poderes de restauración, recolectar las **3 Pistas de Lore** y abrir el **Portal de Convergencia** hacia las Ruinas de Armanya para descubrir la verdad detrás de la caída del planeta.

---

## 2. Requerimientos del Sistema

| Componente | Mínimos (1080p Bajo) | Recomendados (1080p Alto) |
| :--- | :--- | :--- |
| **Sistema Operativo** | Windows 10 (64-bit) / Navegador moderno (Chrome, Edge, Firefox) | Windows 10/11 (64-bit) |
| **Procesador (CPU)** | Intel Core i5-4460 / AMD Ryzen 3 1200 | Intel Core i7-8700 / AMD Ryzen 5 3600 |
| **Memoria RAM** | 8 GB RAM | 16 GB RAM |
| **Gráficos (GPU)** | NVIDIA GTX 960 (2GB VRAM) o equivalente con WebGL 2.0 | NVIDIA RTX 2060 |
| **Almacenamiento** | Juego directo en navegador (sin instalación pesada) | SSD para carga rápida |

---

## 3. Controles del Jugador

| Acción | Teclado / Ratón | Descripción |
| :--- | :--- | :--- |
| **Moverse** | `A` / `D` o Flechas `←` / `→` | Desplaza al héroe lateralmente por las plataformas. |
| **Saltar / Doble Salto** | `Espacio` (pulsar 2 veces) | Realiza un salto ágil; presiona `Espacio` de nuevo en el aire para hacer un **Doble Salto** y alcanzar plataformas altas. |
| **Ataque Básico** | `J` o `Clic Izquierdo` | Ejecuta el ataque principal del héroe activo. |
| **Poder Secreto / Restauración** | `K` o `Clic Derecho` | Activa el poder especial para aturdir enemigos y **restaurar objetos del entorno** (bombas de agua, barricadas, consolas, generadores). |
| **Cruzar Portal Dimensional** | `S` (o `↓` / `E`) | Al estar frente al portal y tener la pista del nivel, viaja a la siguiente dimensión. |
| **Cambio Tag-Team (Nivel 4)** | `1`, `2`, `3` | Alterna en tiempo real entre **Angus (1)**, **Anya (2)** y **Aleek (3)** en las Ruinas Finales. |
| **Menú de Pausa (Stop / Reanudar)** | `Escape` o `P` | Detiene el tiempo y el audio; abre el menú con opciones de **Reanudar**, **Reiniciar Nivel** o **Menú Principal**. |

---

## 4. Personajes Jugables y Poderes

### 4.1 Angus — El Guardián de las Tormentas (Nivel 1: Grieta Árida)
* **Ataque Básico (`J`):** *Zarpazo Eléctrico* (25 daño, golpe corto con retroceso).
* **Poder Secreto (`K`):** *Tormenta en Cadena* (45 daño en área, aturde 2.5s, recarga 4.5s).
* **Intervención Social:** Reactiva **Bombas de Agua** y despeja barreras de raíces secas.

### 4.2 Anya — La Rebelde del Distrito Caos (Nivel 2: Distrito Caos)
* **Ataque Básico (`J`):** *Disparo Acústico* (15 daño, ráfagas rápidas violeta neón).
* **Poder Secreto (`K`):** *Grito Ultrasónico* (35 daño en cono, dash intangible de 0.5s, aturde 3.0s, recarga 3.5s).
* **Intervención Social:** Desactiva **Candados Acústicos** y apacigua barricadas urbanas sin violencia letal.

### 4.3 Aleek — El Estratega del Nexo Orbital (Nivel 3: Nexo Orbital)
* **Ataque Básico (`J`):** *Impacto Telequinético* (20 daño, proyectil cian de largo alcance).
* **Poder Secreto (`K`):** *Campo de Fuerza Cinético* (40 daño en área, cúpula protectora que aturde 2.5s, recarga 4.0s).
* **Intervención Social:** Hackea **Consolas Orbitales** a distancia para apagar compuertas láser.

---

## 5. Interfaz (HUD) y Objetos Especiales

1. **Corazones de Vida (Superior Izquierda):** Cada corazón representa el **100% de energía de un núcleo** (5 corazones = 500 HP). Al perder todos los corazones aparecerá la pantalla de *Game Over* con opciones para **Volver a Intentar** o **Salir del Nivel**.
2. **Pistas de Lore y Puntaje (Superior Derecha):** Muestra las pistas recolectadas (`1/3`, `2/3`, `3/3`) y tu puntuación acumulada al derrotar enemigos, recoger orbes y restaurar el entorno.
3. **Orbes de Estabilidad Dimensional:** Al derrotar monstruos pueden soltar orbes brillantes que restauran vida inmediatamente (+15 HP) con un destello verde.
4. **Generadores de Fractura (Nivel 4):** Tres pilares averiados en las Ruinas Finales. Para vencer a **Ankea** no debes destruirla, sino alternar entre los 3 héroes (`1`, `2`, `3`) y usar sus poderes secretos (`K`) sobre cada generador hasta estabilizar la brecha (`3/3`).
