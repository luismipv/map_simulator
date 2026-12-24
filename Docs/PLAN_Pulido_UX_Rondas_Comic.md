# Plan de Pulido: UX de Herramientas, Escalado de Rondas, Telegraphs y Viñeta Cómic

> **Branch:** `feat/a1-tactical-loop`  
> **Fecha:** 2026-12-23  
> **Estado:** Aprobado para implementación (pendiente de ejecutar)

Este documento reúne el plan acordado para el siguiente pase de **MAP Simulator (*Chill The F Out*)**, enfocado en reducir fricción en tiempo real, diferenciar cada parcial estratégicamente, hacer los obstáculos legibles en el mundo 3D y alinear el cierre del periodo con la identidad visual cómic.

---

## Orden de Implementación

1. **Dock horizontal fijo de herramientas** + atajos de teclado (`1–4`, `Q/W/E`).
2. **Telegraphs visuales en el tablero** para las oleadas de [WaveManager.cs](file:///Users/luismiguelperez/MAP%20Simulator/Assets/Scripts/Managers/WaveManager.cs).
3. **Marco de Acción Cómic** (Opción A) para el cierre del periodo en reemplazo de la pantalla roja plana.
4. **Escalado real P1 → P2 → P3 (Boss)** + políticas con *trade-off* y objetivos secundarios.

---

## 1. Dock Horizontal Fijo de Herramientas

### Problema actual
La pestaña colapsable lateral izquierda (`ACTIONS` / `GLOBAL`) agrega demasiada fricción en un juego en tiempo real: obliga a abrir, buscar, cruzar toda la pantalla hacia el alumno y cambiar de pestaña.

### Diseño propuesto
- **Dock fijo abajo al centro** (estilo *cartuchera del profe* / *Plants vs. Zombies* / *Slay the Spire*), **siempre visible** durante `PartialPhase.InClass`.
- **Distribución:**
  - Individuales: `[1] Tarea` · `[2] Descanso` · `[3] Regañar` · `[4] Asesoría`
  - Separador visual
  - Globales: `[Q] Recreo` · `[W] Chiste` · `[E] Examen`
- **Energía pegada al dock:** medidor justo encima o a la izquierda de los botones para leer disponibilidad en un solo vistazo.
- **Feedback táctico:**
  - Icono grande + mini *post-it* de costo de Energía en la esquina.
  - Borde resaltado en la herramienta activa.
  - Estado oscurecido/atenuado cuando no alcanza la Energía o la herramienta está bloqueada por un Boss.
- **Atajos de teclado:** `1–4` y `Q/W/E` (siempre usando el nuevo **Input System**).
- **En `Preparation`:** ocultar o recoger el dock para dejar limpio el salón y priorizar el acomodo de bancas + botón `INICIAR CLASE`.

### Archivos principales
- `Assets/Scripts/UI/TacticalHUD.cs`
- `Assets/Scripts/Managers/ToolManager.cs`
- `Assets/Scripts/Tools/Individual/ToolButtonUI.cs`
- `Assets/Scripts/Tools/Global/GlobalToolsButtonUI.cs`

---

## 2. Obstáculos Tangibles en el Tablero (Telegraphs Diegéticos)

### Problema actual
El banner superior de texto no alcanza en medio del pánico; el salón debe **avisar por sí solo** dónde y cuándo caerá la amenaza para permitir *parries* tácticos.

### Diseño por oleada
- **Sol en Ventanas (Col. Izq.):**
  - *Telegraph (4s antes):* manchas solares en el piso parpadean en ámbar-naranja + proyección de **franja rayada diagonal cómic** en toda la columna izquierda (`x <= minSeatX + 4.5f`).
  - *Al activarse:* las ventanas brillan más intenso y suben ondas/motas de calor en esas bancas.
- **Chisme Fila Trasera:**
  - *Telegraph (4s antes):* ícono de burbuja de chat/celular rebotando sobre los 2 alumnos candidatos + línea punteada cómic entre ellos.
- **Pánico Focalizado (parry con `Descanso`):**
  - *Telegraph (4s antes):* **anillo rojo pulsante en el piso** bajo las 2 bancas objetivo + contador circular `4 → 3 → 2 → 1` junto a la cabeza.
  - *Si se aplica `Descanso` a tiempo:* el anillo rojo cambia a **escudo azul cómic** en el piso antes del impacto.
- **Hora de Sueño:**
  - *Telegraph/activo:* tinte suave azul/lavanda en el salón (efecto proyector/luz apagada) + partículas `Zzz` flotando desde las bancas.

### Archivos principales
- `Assets/Scripts/Managers/WaveManager.cs`
- `Assets/Scripts/LevelDesign/ClassroomStorytellingProps.cs`
- Nuevo helper visual recomendado: `Assets/Scripts/LevelDesign/WaveTelegraphVisuals.cs` (mallas planas en el piso respetando la pila `Y` / `renderQueue` sin *Z-fighting*).

---

## 3. Escalado Real entre Rondas (P1 → P2 → P3 Boss)

### Problema actual
Entre parciales hoy solo sube la meta numérica de aprendizaje; la misma formación que gana P1 tiende a ganar P2 y P3 sin exigir adaptación.

### Cambios propuestos
1. **Eventos y cambios reales por parcial (visibles desde `Preparation`):**
   - **P1:** Grupo base para armar el primer combo y leer sinergias.
   - **P2 (Complicación):** Entra **1 alumno nuevo** conflictivo (ej. `Bully` o `Ansioso`) o se activa una condición espacial del aula (ej. *"Sol intenso en ventanas"*, *"Sinergias de grupo potenciadas"*).
   - **P3 (Boss real):** Aprovechar `BossRuleType` para alterar el tablero: *"Sillas Atornilladas"*, *"Inspección del Director"* (bloquea 1 herramienta), *"Fiebre de Celulares"*, o rotación de layout (`Filas` → `Grupos` → `Herradura`).
2. **Políticas/Mejoras con *trade-off* (estilo Jokers de *Balatro*):**
   - *Radio extendido:* los `Cool` calman a 2 casillas, pero los `Bully` también molestan a 2.
   - *Café cargado:* `+1` Energía máx, pero entrar en Flow suma `+15` de estrés base.
   - *Monitor de clase:* un `Nerd` en fila frontal comparte parte de su `Asesoría` con su vecino.
3. **Objetivo secundario de riesgo/recompensa (opcional por parcial):**
   - Ej. *"0 Bajas = +$15"*, *"3 alumnos en Flow simultáneo = +1 Energía instantánea"*.

### Archivos principales
- `Assets/Scripts/Roguelike/RoguelikeManager.cs`
- `Assets/Scripts/Roguelike/SchoolPolicyData.cs`
- `Assets/Scripts/Managers/Logic.cs`
- `Assets/Scripts/Students/StudentSpawner.cs`
- `Assets/Scripts/UI/ShopUI.cs`

---

## 4. Viñeta Cómic de Cierre del Periodo (Opción A)

### Problema actual
La pantalla roja plana (`tensionVignette`) lava el contraste de alumnos, fuego y sinergias justo cuando más se necesita legibilidad.

### Diseño aprobado — Marco de Acción Cómic (3 fases)
1. **De `15s` a `10s` (Tensión suave):**
   - En las 4 esquinas aparece una **trama de puntos *Ben-Day halftone*** (rojo/ámbar oscuro `#EF4444` / `#F59E0B`), manteniendo el centro del salón **100% limpio y legible**.
2. **De `10s` a `1s` (Recta final):**
   - Entran **líneas de acción radiales (*speed lines*)** desde los bordes en tinta `#1E1630` con acento `#EF4444`.
   - En cada segundo, el marco hace un *snap* rítmico (`scale 1.0 → 1.03 → 1.0`) sincronizado con el reloj.
   - Un sello cómic inclinado (*«¡CIERRE!»* / *«¡10s!»*) entra con rebote junto al reloj sin tapar bancas.
3. **Al llegar a `0s` (Cierre escolar):**
   - Flash breve tipo viñeta + onomatopeya grande **`¡RIING!`** (borde `#1E1630`, fondo amarillo `#FACC15`) justo antes de abrir la **Boleta del Parcial**.

### Archivos principales
- `Assets/Scripts/Managers/UIManager.cs` (`UpdateExamUI`)
- `Assets/Scripts/UI/TacticalHUD.cs` (o componente nuevo `Assets/Scripts/UI/ComicCountdownVignette.cs` en Canvas overlay)
- `Assets/Graphics/Shaders/` (opcional: shader/sprite ligero de halftone + speed lines para cero impacto en FPS)

---

## Criterios de Éxito al Implementar
- [ ] En `InClass`, todas las herramientas son accesibles con 1 clic o tecla (`1–4`, `Q/W/E`) sin abrir/cerrar menús.
- [ ] El jugador puede **ver en el piso/alumnos** cada oleada 4s antes y esquivar o hacer *parry* con `Descanso`.
- [ ] P1, P2 y P3 obligan a **re-evaluar** el acomodo o uso de herramientas (no solo esperar más puntos).
- [ ] Los últimos 15s del reloj aumentan la adrenalina con el marco cómic manteniendo el centro del salón totalmente legible.
- [ ] Sin uso de `UnityEngine.Input` sin `#if`, sin emojis bitmap y sin romper `ClassRoom.unity`.
