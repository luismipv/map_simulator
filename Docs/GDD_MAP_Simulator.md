# GDD — MAP Simulator (Dirección A2: Classroom Defense + Roguelike)

> **Nota:** Este documento es la **brújula oficial** del rediseño de **MAP Simulator** (rama `development-3d-implementation`). Resume la dirección elegida (**A2**) y se construye de forma incremental en **3 bloques cerrados** para validar la diversión antes de expandir contenido.

---

## 1. Identidad y North Star

**Pitch en una frase:**  
Un juego de **estrategia táctica de salón con progresión roguelike**, donde posicionas alumnos y mobiliario para **defender el aprendizaje contra oleadas de caos escolar** mientras apilas sinergias, **Flow** y **Políticas Escolares** para superar temarios cada vez más difíciles al estilo *Balatro*.

### Referentes de sensación
- **Posicionamiento y lectura táctica:** *Into the Breach* / *Backpack Battles*
- **Oleadas telegrafiadas y defensa por tablero:** *Plants vs. Zombies* (estructura de oleadas, no combate literal)
- **Escalado de números, sellos y sinergias de tienda:** *Balatro*

### Los 3 pilares de diseño
1. **Posicionamiento y Sinergias Espaciales:** Cada asiento importa. Mover alumnos y aprovechar zonas del salón y vecindades es el corazón estratégico.
2. **La cuerda floja *Aburrimiento ↔ Flow ↔ Burnout*:** El estrés no es solo veneno; es el riesgo que debes gestionar cerca del límite para disparar combos de *Flow* sin que los alumnos colapsen.
3. **Escalada exponencial y builds en tienda:** Las partidas crecen por combinatoria (`Base × +Mult × xMult` + Políticas + Mobiliario + Personalidades), logrando alta rejugabilidad sin depender de decenas de niveles artesanales.

---

## 2. Core Loop por Parcial (3 Fases)

```mermaid
flowchart LR
    P["1. Preparacion (Pausa)"] --> C["2. Defensa en Vivo (35-45s)"]
    C --> E["3. Evaluacion en Cascada"]
    E --> T["Tienda Escolar"]
    T -->|"Siguiente Parcial"| P
```

### Fase 1: Preparación *(tiempo pausado)*
- El jugador ve:
  - Los alumnos actuales en el salón (y nuevos ingresos si inició un semestre nuevo).
  - La **Dificultad del Temario** objetivo de este parcial.
  - Las **oleadas de amenazas** anunciadas sobre la barra superior (en Bloque 3).
  - La **Regla del Boss**, si se trata del **Parcial 3 (Examen Final)**.
- **Acomodo libre y gratuito de asientos** usando [DragSynergyWeb.cs](../Assets/Scripts/UI/DragSynergyWeb.cs) y el panel de lectura [StudentInspectorUI.cs](../Assets/Scripts/UI/StudentInspectorUI.cs).
- Cuando la formación está lista, el jugador presiona **"¡Iniciar Clase!"**.

### Fase 2: Defensa en Vivo *(35–45 segundos)*
- Corren las sinergias espaciales y golpean las oleadas en los momentos marcados.
- Incluye **botón de velocidad `x2`** y cierre anticipado automático cuando todos los alumnos terminan o salen.
- **Recurso escaso — Energía del Maestro:**
  - Barra de **0 a 4 puntos**, con recarga lenta (~1 punto cada 10s).
  - Elimina el spam de herramientas y convierte cada intervención en una decisión táctica real.
  - **Mover a un alumno durante la clase cuesta 1 de Energía** (gratis en Preparación). Mantiene viva la jugada estrella de reubicar a un alumno `Finished` (Tutor) al lado de uno rezagado.

### Fase 3: Evaluación en Cascada + Tienda Escolar
- Conteo animado fila por fila en [EvaluationScreenManager.cs](../Assets/Scripts/Managers/EvaluationScreenManager.cs):
  1. Conocimiento acumulado en clase.
  2. *¡PAM!* Bono de cierre en **Flow**.
  3. *¡PAM!* Disparo de **Políticas de Examen**.
  4. *¡CRACK!* Penalización si cerró con estrés crítico (Ataque de Pánico: `-25%`).
  5. Conversión de **Puntos Extra** (todo lo que excede el 100% del temario) en presupuesto extra (`$`) para la Tienda.
- **Tienda Escolar:** antes del siguiente parcial, el jugador gasta `currentMoney` en mejoras que moldean su build.

---

## 3. Estructura de Run: 8 Semestres × 3 Parciales

Una run completa consta de **24 parciales cortos (~20–30 minutos)**. Cada semestre representa un grado académico más exigente, justificando con humor por qué los números escalan exponencialmente.

| Semestre (Ante) | Temática del Temario | Meta Parcial 1 → 2 → **Final (Boss)** |
| :--- | :--- | :--- |
| **1. Primaria Baja** | Sumas y restas | `100` → `140` → **`200`** |
| **2. Primaria Alta** | Fracciones | `250` → `350` → **`500`** |
| **3. Secundaria** | Álgebra | `650` → `900` → **`1,300`** |
| **4. Preparatoria** | Trigonometría | `1,800` → `2,500` → **`3,500`** |
| **5. Universidad** | Cálculo | `5,000` → `7,000` → **`10,000`** |
| **6. Ingeniería** | Termodinámica | `14,000` → `20,000` → **`28,000`** |
| **7. Maestría** | Tesis | `40,000` → `55,000` → **`80,000`** |
| **8. Doctorado** | Física Cuántica | `110,000` → `150,000` → **`220,000`** |
| *9+ (Modo Infinito)* | *Post-Doc / Premio Nobel* | *Escala exponencial sin techo* |

> Los valores exactos de la curva se calibrarán en pruebas del Bloque 2; la tabla define la **forma exponencial** del escalado.

### Ritmo de cada Semestre
- **Parcial 1:** Introductorio (establece la nueva escala de temario).
- **Parcial 2:** Avanzado (oleadas más exigentes).
- **Parcial 3 (Examen Final / Boss):** Meta más alta + **1 Regla Especial de Jefe** que obliga a rearmar el tablero.
- Al vencer un Boss, el jugador puede **reclutar 1 alumno nuevo** (y en semestres clave pasar a un layout más grande de `LayoutData`).

### Riesgo, Consecuencias y Derrota
- **Estrés heredado (`Snowball`):** **30%** del estrés con el que cada alumno cierra un parcial se conserva al inicio del siguiente.
- **Estado "En Riesgo":** Reprobar un parcial marca al alumno *En Riesgo*. Un segundo parcial reprobado —o llegar a `Burnout` y agotar `burnoutTimeLimit`— se convierte en **Baja (`DroppedOut`)**.
- **Game Over:** Ocurre al alcanzar `maxDropouts` o si reprueba más de la mitad del salón en un parcial.

### Segundo Modo Futuro (Desbloqueable)
- **Examen Nacional / Ranking del Salón:** Usa el mismo motor, pero reemplaza el aprobado individual por una **meta de puntaje grupal** donde los alumnos estrella pueden cargar al resto del grupo.

---

## 4. Fórmula de Números estilo Balatro (Sin Disonancia Ludonarrativa)

Para que los números crezcan sin romper la lógica escolar ("nadie saca 4,000 de calificación"):
- **Estrés (`0%` a `100%`):** Barra fija de riesgo/vida que defiendes contra las oleadas.
- **Dominio del Temario (`0%` a `100%`):** Barra visual legible contra la **Dificultad del Temario** del parcial (ej. `1,450 / 1,300` se muestra como `100% + 150 extra`).
- Al superar el `100%`, el alumno entra en estado **`Finished` (Tutor)** y **sigue generando Puntos Extra** que se convierten en `$` al cerrar el parcial.

### Ecuación de 3 capas por alumno

```text
Aprendizaje/seg = (Base + BonosBase) * (1 + Suma(+Mult)) * Producto(xMult)
```

| Capa | Equivalente *Balatro* | Ejemplos en *MAP Simulator* |
| :--- | :--- | :--- |
| **`Base + BonosBase`** | *Chips* | Tasa base del alumno (`~2.5/s`), Manuales de Estudio permanentes, Pizarrón Inteligente (`+5` en fila 1), ráfagas de `Homework`. |
| **`+Mult` (sumativo)** | *+Mult* | Bono de zona favorita (`+0.4`), `+0.3` por cada Tutor en el salón, `+0.5` por cada alumno en *Flow*. |
| **`xMult` (multiplicativo)** | *xMult* | **Flow (`x2.0`)**, **Aura de Tutor (`x2.0`)**, Políticas raras (*Lobo Solitario `x3.0`*, *Presión de Diamante `x2.5`*). |

### Curva de Flow (riesgo / recompensa)
- Tasas base calibradas para dar margen táctico (ej. alumno Normal: estrés `~2.2/s`, aprendizaje `~2.5/s`; evitar el burn-out en 20s del prototipo actual).
- **Franja de Flow:** Estrés entre **55% y 80%**.
- Al entrar en **Flow**, se aplica `x2.0` aprendizaje (y estrés acelerado) durante **`flowDuration` segundos** reales (corregir el bug actual donde `currentFlowTimer` nunca se descuenta).
- Los sellos de [Multiplier.cs](../Assets/Scripts/UI/Multipliers/Multiplier.cs) se disparan en cascada con pitch ascendente (`UI_Stamp_Play`) al activar sinergias, Tutor o *Flow*.

---

## 5. Las 6 Personalidades y Sinergias Clave

Se podan las **21 reglas decimales actuales** (`Assets/Synergies/`) a **~8 interacciones fuertes y memorables** (el resto queda neutro `1.0`). Cada personalidad implementa su lógica en subclases de [StudentPersonalitySO.cs](../Assets/Scripts/Students/Personalities/StudentPersonalitySO.cs) (`EvaluateSpecialBehaviors`).

| Personalidad | Rasgo propio | Sinergia / Combo fuerte | Conflicto fuerte |
| :--- | :--- | :--- | :--- |
| **Nerd** | `x1.5` aprendizaje en fila delantera. Al llegar a `Finished` otorga aura de **Tutor (`x2.0`)** a vecinos. | **Nerd + Nerd:** grupo de estudio (`x1.4` aprendizaje ambos). | **Nerd + Bully:** intimidado (`x1.8` estrés al Nerd). |
| **Flojo (`Slacker`)** | Lento de base. Si estrés `< 30%` se distrae; si estrés `>= 75%` entra en **Pánico Productivo (`x2.5` aprendizaje)**. | **Flojo + Nerd/Tutor:** copia apuntes (`x1.6` aprendizaje). | **Flojo + Flojo:** contagio acelerado de chisme/distracción. |
| **Ansioso (`Anxious`)** | Aprende rápido (`x1.3`) pero se estresa rápido (`x1.6`). Si entra en `Burnout`, mete `+25` estrés a sus vecinos. | **Ansioso + Cool:** calma total (`x0.5` estrés al Ansioso). | **Ansioso + Ansioso:** espiral de pánico (`x1.5` estrés mutuo). |
| **Bully** | Resiste mucho estrés; casi ignora `Homework`. **Molesta a vecinos** (+estrés) salvo si está en la **fila delantera** (vigilado). | **Combo emergente — Bully + Flojo:** el estrés que provoca el Bully *enciende* el Pánico Productivo del Flojo. | Cualquier vecino sensible (`Nerd`, `Ansioso`). |
| **Buena Onda (`Cool`)** | Al entrar en **Flow**, contagia *Flow* a sus vecinos *(ya implementado en [StudentScript.cs](../Assets/Scripts/Students/StudentScript.cs))*. | Pegamento del salón: calma al **Ansioso** y dispara cadenas de *Flow*. | **Cool + Bully:** pierde su aura positiva. |
| **Normal** | Estable; recibe **`x1.5` efecto de herramientas** del maestro. | Sirve de separador neutral contra conflictos/chisme o como objetivo eficiente de `Homework`/`Tutoring`. | Ninguno. |

---

## 6. Herramientas del Maestro y Costos en Energía

**Recurso:** Energía del Maestro (`0–4` pts, recarga ~1 pt cada 10s en Defensa en Vivo). Además, se activa por fin `currentRestCooldown` en [Tool_Relax.cs](../Assets/Scripts/Tools/Individual/Tool_Relax.cs) / [StudentScript.cs](../Assets/Scripts/Students/StudentScript.cs).

| Acción / Herramienta | Tipo | Costo (Energía) | Rol táctico |
| :--- | :--- | :---: | :--- |
| **Mover asiento (en clase)** | Espacial | **1** *(0 en Preparación)* | Reubicar Tutores `Finished`, aislar distracciones o detonar contagio de `Cool`. |
| **Relax (`Tool_Relax`)** | Individual | **1** | Salvar de Burnout, limpiar racha de `Homework` y dar respiro breve. |
| **Regaño (`Tool_Nag`)** | Individual | **1** | Cortar distracción o frenar cadenas de chisme (caro si se usa por error). |
| **Tarea (`Tool_Homework`)** | Individual | **1** | Inyección de `+Base` y empuje rápido de estrés hacia la zona de **Flow**. |
| **Asesoría (`Tool_Tutoring`)** | Individual | **2** | Buff concentrado y alivio de estrés; ocupa al maestro (`isTeacherBusy`) unos segundos. |
| **Chiste (`Global_Joke`)** | Global | **2** | Alivio masivo con riesgo según personalidad; excelente para levantar la moral tras una oleada. |
| **Examen Sorpresa (`Global_SurpriseExam`)** | Global | **2** | Riesgo/recompensa: dispara estrés para empujar a todo el grupo a *Flow* o *Pánico Productivo*. |
| **Recreo (`Global_Break`)** | Global | **3** | Botón de emergencia para resetear estrés del salón a costa de perder tiempo de clase. |

> **Mejora de UX obligatoria:** En [StudentScript.cs](../Assets/Scripts/Students/StudentScript.cs), separar **clic para aplicar herramienta** (clic izquierdo con herramienta equipada) de **clic para inspeccionar** (clic derecho o modo selección sin herramienta), evitando que el `StudentInspectorUI` salte cada vez que se aplican acciones rápidas.

---

## 7. Economía, Tienda y Capa Defense

### Tienda entre parciales (gasto de `currentMoney`)
1. **Políticas Escolares *(máx. 5 slots — estilo Jokers)*:**  
   Pasivas permanentes que definen la build y se pueden vender para pivotar.  
   *Ejemplos:* *"Café para todos"* (empiezan con +40% estrés), *"Efecto Dominó"* (entrar en Flow da +Base instantáneo a vecinos), *"Lobo Solitario"* (`x3.0` sin vecinos), *"Regaño Motivacional"* (`Nag` en distraído activa Flow 4s), *"Tutoría Solidaria"* (Tutores reducen estrés de vecinos).
2. **Manuales de Estudio *(estilo Cartas de Planeta)*:**  
   Mejoran permanentemente el **`+Base`** de una personalidad o zona durante toda la run (ej. *"Manual de Álgebra: Nerds +4 Base"*).
3. **Útiles / Consumibles *(máx. 2–3 slots — estilo Tarot)*:**  
   Usos de un disparo para manipular el salón: *"Orientación Vocacional"* (cambia personalidad), *"Café Doble"* (activa Flow instantáneo), *"Beca"* (duplica `$` del alumno).
4. **Mobiliario / Torres *(colocables en el salón — Bloque 3)*:**  
   - **Ventilador:** Enfría estrés de 2–3 sillas en su cono.
   - **Caja de Celulares:** Bloquea oleadas de distracción en un radio.
   - **Pizarrón Inteligente:** Aumenta `+Base` de la fila delantera.
   - **Cafetera:** Sube estrés inicial de sillas vecinas para acelerar entrada a *Flow*.

### Oleadas telegrafiadas *(Bloque 3)*
La barra de tiempo superior muestra íconos aproximándose con anticipación para reemplazar RNG invisible por planeación táctica:
- **Chisme / Celulares:** Entra por la fila de atrás e intenta distraer.
- **Hora después de comer:** Reduce aprendizaje y adormece a alumnos con estrés bajo.
- **Ola de calor:** Incrementa el estrés pasivo en todo el salón durante unos segundos.
- **Pánico pre-examen:** Pulso de estrés global antes del cierre; castiga a quienes estén sobre 80%.

### Jefes de Parcial (Parcial 3 de cada Semestre)
- **Inspección del Director:** Prohibido usar `Relax` o `Break`.
- **Sillas Atornilladas:** Prohibido mover alumnos una vez que inicia la clase.
- **Celulares de Moda:** Las distracciones se contagian al doble de radio.
- **Examen Departamental:** Quien cierre con estrés `>= 80%` reprueba automáticamente.
- **Mesa Redonda:** Alumnos con 2 o más vecinos acumulan doble estrés.

---

## 8. Mapeo con el Código Actual y Roadmap en 3 Bloques

### Inventario de reutilización
| Estado | Scripts / Assets |
| :--- | :--- |
| **Se conservan (~75%)** | [Student3D.cs](../Assets/Scripts/Students/3DPerspective/Student3D.cs), VFX y animaciones, [AudioManager.cs](../Assets/Scripts/Managers/AudioManager.cs) + [AudioManagerEditor.cs](../Assets/Editor/AudioManagerEditor.cs), los 5 `LayoutData`, [DragSynergyWeb.cs](../Assets/Scripts/UI/DragSynergyWeb.cs), [Multiplier.cs](../Assets/Scripts/UI/Multipliers/Multiplier.cs), [StudentInspectorUI.cs](../Assets/Scripts/UI/StudentInspectorUI.cs), [EvaluationScreenManager.cs](../Assets/Scripts/Managers/EvaluationScreenManager.cs). |
| **Se refactorizan** | [Logic.cs](../Assets/Scripts/Managers/Logic.cs) (fases + Energía del Maestro + velocidad `x2`), [StudentScript.cs](../Assets/Scripts/Students/StudentScript.cs) (fórmula 3 capas, `flowDuration` real, `currentRestCooldown`, separación clic herramienta vs. inspección), [SpatialManager.cs](../Assets/Scripts/Managers/SpatialManager.cs) (respetar `enableSynergies` + zonas/mobiliario), [ExamManager.cs](../Assets/Scripts/Managers/ExamManager.cs) (evaluación en cascada, `Snowball`, estado *En Riesgo*, Puntos Extra → `$`), `TeacherTool`/`GlobalTool` (`energyCost`), `Assets/Personalities/` y `Assets/Synergies/`. |
| **Se archivan temporalmente** | Los **6 niveles de tutorial** (`Nivel_1` a `Nivel_6`). Al cerrar el Bloque 2 se reemplazará por 1 solo tutorial interactivo de ~60 segundos. |

### Roadmap de implementación

#### Bloque 1 — Base A1 jugable *(validar diversión sin tienda)*
- [ ] Máquina de estados del parcial en `Logic.cs`: `Preparation` → `InClass` (35–45s + `x2`) → `Evaluation`.
- [ ] **Energía del Maestro** (0–4 pts, recarga lenta, costo al usar herramientas o mover sillas en vivo).
- [ ] Fórmula `Base × +Mult × xMult` + **Dominio del Temario** (`0–100%` + Puntos Extra sin techo).
- [ ] Correcciones clave: timer real de `flowDuration`, activación de `currentRestCooldown`, `enableSynergies` y separación de clic de herramienta vs. inspección.
- [ ] Podar `Assets/Synergies/` a ~8 reglas fuertes e implementar `EvaluateSpecialBehaviors` para `Bully`, `Anxious`, `Nerd` y `Normal`.
- [ ] *Criterio de éxito:* jugar 3 parciales seguidos y sentir que armar el salón y disparar *Flow* ya es divertido por sí solo.

#### Bloque 2 — Capa Balatro *(la run y la rejugabilidad)*
- [ ] Estructura de **8 Semestres × 3 Parciales** (curva de Temario + reclutamiento de alumno tras Boss).
- [ ] `Snowball` real (30% estrés heredado) + estado **En Riesgo**.
- [ ] `SchoolPolicySO` (8–12 Políticas Escolares), Manuales de Estudio y Útiles consumibles.
- [ ] Pantalla de **Tienda Escolar** gastando `currentMoney` + **Evaluación en cascada** animada.
- [ ] Primeros **3–4 Jefes de Parcial** (Parcial 3).

#### Bloque 3 — Capa Defense A2 *(oleadas y tablero)*
- [ ] Sistema de **Oleadas telegrafiadas** sobre la barra superior del parcial (`WaveEventSO`).
- [ ] **Mobiliario comprable** colocable en el salón (*Ventilador, Caja de Celulares, Pizarrón Inteligente, Cafetera*).
- [ ] Integración de los 5 `LayoutData` en progresión de escuelas + 1 tutorial corto de 60s.
- [ ] *(Post-MVP)* Estilos de Profesor, Eventos Narrativos entre parciales y Modo **Examen Nacional / Ranking**.
