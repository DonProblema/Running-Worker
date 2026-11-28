# Running Worker — Análisis técnico, potencial comercial y hoja de ruta

*Fecha del análisis: 28 de noviembre de 2026 · Rama: `claude/unity-game-analysis-gxq7ow`*

---

## 0. Resumen ejecutivo (léelo primero)

| Pregunta | Respuesta corta |
|---|---|
| ¿Funciona el proyecto? | Sí como prototipo (es el *Prototype 3* del curso Unity Junior Programmer ampliado): correr, saltar obstáculos, recoger hamburguesas, Game Over y reinicio. |
| ¿Tiene bugs? | Sí, 9 corregidos en ramas (gravedad acumulada al reiniciar, Game Over repetido, puntos después de morir, tests que no compilan, sistema de récords que nadie llama, etc.). |
| ¿Problemas de seguridad? | **Sí.** Unity **2020.3.40f1** está afectado por **CVE-2025-59489** (corregido en 2020.3.49f1) y la rama 2020.3 ya no tiene soporte. |
| ¿Se puede publicar hoy en Google Play? | **No.** Google Play exige *target API 36* (Android 16) para apps nuevas desde el 31-ago-2026 y compatibilidad con páginas de memoria de 16 KB. Unity 2020.3 no puede hacer ninguna de las dos. **Hay que migrar a Unity 6.3 LTS.** |
| ¿Se puede vender/monetizar con los assets actuales? | **No.** Los personajes, obstáculos, partículas, música y efectos de sonido (`Assets/Course Library`) tienen licencia **"not for commercial use"**. Hay que reemplazarlos o comprarlos. |
| ¿Tiene potencial? | Sí, **como proyecto de aprendizaje y portafolio con ingresos modestos**. Los *endless runners* son un género muy saturado; ganar dinero real depende de un tema diferenciador, de la retención y de invertir en adquisición de usuarios. |
| Recomendación | 1) Fusionar las ramas de arreglos. 2) Migrar a Unity 6.3 LTS. 3) Reemplazar assets. 4) Lanzar primero en **web (itch.io / CrazyGames)** para validar gratis, luego **Android**. 5) Monetizar con **anuncios recompensados + IAP "Quitar anuncios" + skins**. |

---

## 1. Estado actual del proyecto

### 1.1 Estructura

```
Assets/
├── Scripts/            ← 6 scripts C# (todo el código del juego)
│   ├── PlayerController.cs   salto, colisiones, UI, puntuación, reinicio
│   ├── SpawnManager.cs       genera obstáculo + hamburguesa cada 1.5–5 s
│   ├── MoveLeft.cs           desplaza fondo/obstáculos a 20 u/s
│   ├── RepeatBackground.cs   fondo infinito
│   ├── XMLManager.cs         guarda récords en XML (no estaba conectado)
│   └── HighScoreEntry.cs
├── Tests/              ← tests NUnit (vacíos y sin compilar)
├── Scenes/Prototype 3.unity  ← única escena
├── Prefabs/            Obstacle, Hamburger
├── Course Library/     ← assets del curso (Synty, Cron Audio) – NO comerciales
├── POLYGON city pack/  ← materiales de ciudad
├── Asphalt_materials/  ← Asset Store (uso comercial permitido por EULA estándar)
├── AddOns/Mg3D_Food/   ← add-on de Unity Microgames (comida)
└── TextMesh Pro/
```

- **Motor:** Unity 2020.3.40f1 (Built-in Render Pipeline, Input Manager clásico).
- **Plataforma objetivo actual:** WebGL (hay un build en el repo) / Standalone.
- **Controles:** sólo tecla **Espacio** (saltar) y **R** (reiniciar) → *no jugable en móvil*.

### 1.2 Calidad del código

Es código típico de curso: funciona, pero `PlayerController` hace de todo (física, UI, puntuación, estado del juego, reinicio), se usan `GameObject.Find` por nombre, no hay *object pooling* y el estado global (`Physics.gravity`) se modificaba sin restaurarse correctamente. Es una base pequeña (≈250 líneas), por lo que **refactorizar es barato** ahora y caro después.

---

## 2. Errores encontrados y corregidos

Todos los arreglos están en ramas separadas; **`main` no se ha tocado**.

| # | Severidad | Problema | Arreglo | Rama |
|---|---|---|---|---|
| 1 | Alta | `Tests.asmdef` referencia un ensamblado `"Scripts"` que **no existe** → los tests no pueden ver el código del juego. | Nuevo `RunningWorker.asmdef` y tests reales (XML, dificultad, tabla de récords). | `claude/fix-gameplay-bugs` |
| 2 | Alta | La gravedad se **multiplica** cada vez que la escena se recarga si no se pasa por `RestartGame` (y el reset usaba 9.8 en vez del valor real 9.81). | Se guarda la gravedad por defecto una sola vez y se aplica el modificador encima. | `claude/fix-gameplay-bugs` |
| 3 | Media | Tocar otro obstáculo tras morir **repite** explosión, sonido y animación de muerte. | `GameOver()` sólo se ejecuta una vez. | `claude/fix-gameplay-bugs` |
| 4 | Media | Se pueden **sumar puntos después de morir**. | Comprobación de estado. | `claude/fix-gameplay-bugs` |
| 5 | Media | La hamburguesa tiene colisionador sólido: el jugador **choca físicamente** con ella y es empujado. | Prefab convertido en *trigger* + `OnTriggerEnter`. | `claude/fix-gameplay-bugs` |
| 6 | Media | El sistema de récords (`XMLManager`) **no está en la escena ni lo llama nadie**: el commit "Added Highscore system" no tiene efecto. | `XMLManager.GetOrCreate()` + guardado al morir + "Best" en pantalla. | `claude/mobile-features` |
| 7 | Media | `XMLManager` no libera el `FileStream` si hay excepción y un XML corrupto **bloquea el juego**. | `using` + `try/catch`. | `claude/fix-gameplay-bugs` |
| 8 | Baja | La corrutina de *spawn* sigue en bucle tras el Game Over; doble clic en Start lanza dos corrutinas. | Corrutina controlada. | `claude/fix-gameplay-bugs` |
| 9 | Baja | `Debug.Log` en cada punto (coste en móvil); `Find("Player")` frágil. | Eliminado / `FindObjectOfType`. | `claude/fix-gameplay-bugs` |
| 10 | Repo | `Logs/`, `UserSettings/`, `WebGL Builds/` y `connectwebgl.zip` (8.5 MB) versionados. | `.gitignore` estándar de Unity; dejan de versionarse. | `claude/repo-hygiene` |

> ⚠️ **Importante:** este entorno no tiene Unity Editor, así que **el código no se ha compilado ni ejecutado**. Se escribió con cuidado para la API de Unity 2020.3, pero ábrelo en el Editor, revisa la consola y ejecuta *Window → General → Test Runner → EditMode → Run All* antes de fusionar.

---

## 3. Seguridad y actualizaciones obligatorias

### 3.1 Vulnerabilidad CVE-2025-59489 (crítica para apps publicadas)

En octubre de 2025 Unity publicó una vulnerabilidad que afecta a las aplicaciones creadas con Unity 2017.1 en adelante (carga de código arbitrario mediante argumentos de línea de comandos / *intents* en Android). Para la rama 2020.3 la versión corregida es **2020.3.49f1**; este proyecto usa **2020.3.40f1**.

- Si alguna vez publicaste un build (por ejemplo el WebGL o un APK), **recompílalo** con una versión parcheada.
- Fuente: [Unity Security Advisory](https://unity.com/security/sept-2025-01), [OSV](https://osv.dev/vulnerability/CVE-2025-59489).

### 3.2 Requisitos de Google Play que bloquean Unity 2020.3

| Requisito | Estado con Unity 2020.3 |
|---|---|
| *Target API 36* (Android 16) para apps nuevas y actualizaciones desde el **31-ago-2026** ([Google](https://support.google.com/googleplay/android-developer/answer/11926878)) | ❌ Gradle/AGP de 2020.3 no lo soporta |
| Páginas de memoria de **16 KB** (Android 15+) | ❌ Sólo soportado en 2022.3.56f1+ / Unity 6 ([Unity](https://discussions.unity.com/t/info-unity-engine-support-for-16-kb-memory-page-sizes-android-15/1589588)) |
| 64-bit (ARM64) | ✅ con IL2CPP (configurado en `claude/mobile-features`) |

### 3.3 Recomendación: migrar a **Unity 6.3 LTS**

- Unity 6.3 LTS es la LTS actual, con soporte hasta **diciembre de 2027** ([Unity](https://unity.com/releases/unity-6/support)). Unity 6.0 LTS terminó su soporte en octubre de 2026.
- **Unity Personal es gratis** hasta 200 000 USD de ingresos/financiación anual y, desde Unity 6, la pantalla "Made with Unity" es opcional ([Unity](https://unity.com/products/unity-personal)). El *Runtime Fee* fue cancelado.

**Pasos de migración (hacerlo en una rama nueva, p. ej. `upgrade/unity-6.3`):**

1. Fusionar primero `claude/repo-hygiene` y `claude/fix-gameplay-bugs` (y opcionalmente `claude/mobile-features`).
2. Hacer copia de seguridad / commit limpio.
3. Unity Hub → *Add* → instalar 6.3 LTS con módulos **Android Build Support (OpenJDK + SDK/NDK)** e **iOS Build Support**.
4. Abrir el proyecto con 6.3 y aceptar la actualización de la API (*API Updater*).
5. *Window → Package Manager*: actualizar todos los paquetes. Eliminar los que no uses:
   - `com.unity.collab-proxy` (Plastic/Unity Version Control) si usas sólo Git.
   - `com.unity.connect.share` (publicación WebGL antigua) si no la usas.
   - `com.unity.ide.vscode` está obsoleto; para VS Code usar la extensión oficial de Unity con `com.unity.ide.visualstudio`.
6. Comprobar que TextMesh Pro se migra (en Unity 6 está dentro de `com.unity.ugui`).
7. *Player Settings → Android*: Target API = **36**, Minimum API ≥ 23, IL2CPP, ARM64.
8. Ejecutar los tests y jugar una partida completa.
9. (Opcional pero recomendado) Pasar a **URP** (mejor rendimiento en móvil) y al **nuevo Input System**.

---

## 4. Licencias de assets — bloqueo para monetizar

| Carpeta | Licencia | ¿Uso comercial? |
|---|---|---|
| `Course Library/` (personajes Synty, obstáculos, partículas) | `_LICENSE.txt`: *"not for commercial use"* | ❌ **No** |
| `Course Library/Sound/` (Cron Audio, cabled_mess) | Mismo archivo: comprar para uso comercial | ❌ **No** |
| `POLYGON city pack/` | Asset Store (verificar en tu cuenta que lo "compraste"/descargaste) | ✅ probable (EULA estándar) |
| `Asphalt_materials/` | Asset Store, EULA estándar | ✅ |
| `AddOns/Mg3D_Food/` | Add-on de Unity Microgames | ⚠️ verificar en el Asset Store |

**Opciones para sustituir:**

- **Gratis (CC0, uso comercial libre):** [Kenney.nl](https://kenney.nl) (personajes, ciudad, sonidos), [Quaternius](https://quaternius.com) (personajes animados low-poly), [Mixamo](https://www.mixamo.com) (animaciones), Freesound filtrando por CC0, [OpenGameArt](https://opengameart.org) (revisar licencia de cada archivo).
- **De pago:** los mismos packs de Synty en el Asset Store (frecuentes rebajas de 50–70 %) mantienen el estilo actual.
- Lo más diferenciador: **un personaje propio** (el "Worker") con identidad visual; es lo que la gente recuerda y lo que se puede vender como skins.

---

## 5. Potencial de mercado

### 5.1 Género y competencia

- Los **endless runners** (Subway Surfers, Temple Run, Jetpack Joyride…) son de los géneros más jugados en móvil, pero también de los **más saturados**. La mayoría de clones hipercasuales generan muy poco.
- Lo que sí funciona para un desarrollador independiente: **un gancho temático claro** + **sesiones cortas** + **progresión que invite a volver** (misiones diarias, colección de personajes).

### 5.2 Ideas de diferenciación (aprovechando el nombre "Running Worker")

1. **"Llega tarde al trabajo"**: el trabajador corre por la ciudad para fichar a tiempo. Cada partida es una "jornada"; obstáculos temáticos (conos, carritos de café, compañeros con papeles, jefe).
2. **Profesiones como skins**: ya tienes la idea en los prefabs (médico, obrero, camarera, ejecutivo, granjero). Cada profesión con una habilidad (el obrero rompe un obstáculo, el médico tiene una vida extra…). *Con assets propios o con licencia.*
3. **Comida como power-ups**: café = velocidad/escudo, hamburguesa = puntos, donut = imán. Ya existe la mecánica de comida y el pack de 7 alimentos.
4. **Mundos**: ciudad → granja → puerto (las texturas de fondo City/Town/Nature ya sugieren esto).

### 5.3 Plataformas

| Plataforma | Coste | Ventajas | Inconvenientes |
|---|---|---|---|
| **Web (itch.io, CrazyGames, Poki, GameDistribution)** | Gratis | Ya tienes build WebGL; validación rápida; los portales comparten ingresos por anuncios | Ingresos bajos por jugador; los portales grandes exigen calidad mínima |
| **Android (Google Play)** | 25 USD una vez | Mayor audiencia, monetización con anuncios fuerte | Cuentas personales nuevas: **prueba cerrada con 12 testers durante 14 días** antes de producción ([Google](https://support.google.com/googleplay/android-developer/answer/14151465)) |
| **iOS (App Store)** | 99 USD/año + necesitas un Mac | Jugadores que gastan más (ARPU mayor) | Revisión más estricta; ATT limita anuncios personalizados |
| **Steam / PC** | 100 USD por juego | — | Un runner simple no encaja con el público de Steam; no recomendado salvo que el juego crezca mucho |

**Recomendación:** web primero (semana 1–2, medir si la gente rejuega) → Android (abrir prueba cerrada en cuanto tengas una versión jugable, por el plazo de 14 días) → iOS si los datos de Android son buenos.

---

## 6. Monetización: qué implementar

### 6.1 Modelo recomendado: *free-to-play* híbrido

| Fuente | Implementación | Por qué |
|---|---|---|
| **Anuncio recompensado** (*rewarded*) | "Ver anuncio para continuar" tras morir (1 vez por partida) y "duplicar monedas" al final | Es el formato con mejor eCPM y el jugador lo elige; no daña la retención |
| **Intersticial** | Como mucho cada 2–3 partidas o cada ≥ 90 s, nunca en la primera sesión | Ingreso extra, pero si abusas la gente desinstala |
| **IAP "Quitar anuncios"** | 1,99–3,99 USD, no consumible (sigue permitiendo recompensados opcionales) | Clásico, convierte bien en juegos casuales |
| **IAP skins/personajes** | Personajes/profesiones, efectos de estela | Ingreso sin afectar al equilibrio |
| **Moneda blanda** | Monedas recogidas en la partida → tienda de skins y mejoras de power-ups | Motor de retención; se combina con "duplicar monedas" |
| **Starter pack / pase de temporada** | Más adelante, cuando haya contenido | Sólo si hay una base de jugadores |

### 6.2 SDKs (elige una ruta)

- **Anuncios:** *Unity LevelPlay* (mediación de ironSource, integración nativa con Unity) **o** *Google AdMob* (plugin oficial para Unity). Para empezar, uno solo; añadir mediación cuando haya tráfico.
- **Compras:** *Unity IAP* (`com.unity.purchasing`), que soporta Google Play Billing y App Store.
- **Analítica:** *Unity Analytics* (UGS) o *Firebase Analytics* + *Crashlytics*.
- **Ajustes remotos:** *Unity Remote Config* o *Firebase Remote Config* para ajustar dificultad y frecuencia de anuncios sin publicar una actualización.

### 6.3 Cumplimiento legal (obligatorio para anuncios)

- **Política de privacidad** pública (URL) — obligatoria en Google Play y App Store.
- **Consentimiento GDPR/UE** con una CMP certificada por Google (p. ej. *Google UMP*, incluido en AdMob) para mostrar anuncios en el EEE/Reino Unido.
- **iOS ATT** (App Tracking Transparency) antes de usar el IDFA.
- Formulario **Data safety** (Google) y **Privacy Nutrition Labels** (Apple).
- Clasificación por edades **IARC**. *Evita declarar que el juego es para menores de 13*: entraría en la política de Familias/COPPA, que restringe mucho los anuncios.

### 6.4 Expectativas realistas

- Indicadores a vigilar: **retención D1 > 35 %**, **D7 > 10 %**, duración de sesión, **ARPDAU** (ingreso medio por usuario activo diario).
- Sin inversión en publicidad (adquisición de usuarios), un runner independiente suele quedarse en cientos o pocos miles de descargas: ingresos de **decenas a cientos de USD**. Para más, hay que tener una retención buena y reinvertir en UA cuando el coste por instalación sea menor que el valor del jugador (LTV > CPI).
- Aun así el proyecto tiene mucho valor como **portafolio**: un juego publicado con anuncios, IAP, analítica y CI demuestra exactamente lo que buscan los estudios.

---

## 7. Mejoras y funcionalidades propuestas

### 7.1 Ya implementadas en la rama `claude/mobile-features`

- Salto con **toque de pantalla / clic** (ignora toques sobre botones).
- **Dificultad progresiva**: velocidad de 20 a 40 en 2 minutos y obstáculos más frecuentes (`GameDifficulty.cs`).
- **Puntuación por distancia** + 10 por hamburguesa; la comida aparece con un 70 % de probabilidad.
- **Récords persistentes** (top 10 en XML) con "Best" en el HUD y "New record" al morir.
- `targetFrameRate = 60` en móvil; menos basura de memoria al actualizar el texto.
- **Player Settings para móvil**: nombre "Running Worker", horizontal, IL2CPP + ARM64, *bundle id* `com.DonProblema.RunningWorker` (cámbialo si quieres otro: **no se puede cambiar tras publicar**).

### 7.2 Jugabilidad (siguiente paso)

1. **Doble salto** o **deslizarse** (deslizar hacia abajo) para tener más decisiones por obstáculo.
2. **Variedad de obstáculos** (bajos, altos, en grupo) y patrones diseñados en lugar de 100 % aleatorios.
3. **Monedas** en arcos/líneas para guiar al jugador.
4. **Power-ups**: escudo, imán, multiplicador ×2, cámara lenta.
5. **Menú de pausa**, pausa automática al salir de la app (`OnApplicationPause`).
6. **Pantalla de Game Over** con: puntuación, récord, botón "Continuar (anuncio)", "Duplicar monedas", "Reintentar".
7. **Feedback** ("juice"): vibración (*haptics*), *screen shake* al chocar, sonido al recoger, animación del contador.

### 7.3 Meta-juego y retención

- Tienda de personajes/skins con moneda blanda.
- **Misiones diarias** ("salta 50 veces", "recoge 20 hamburguesas") y **recompensa diaria**.
- **Logros y tablas de clasificación**: Google Play Games Services / Game Center.
- **Guardado en la nube** (Unity Cloud Save o Play Games Saved Games).
- **Localización** español/inglés (paquete `com.unity.localization`) — duplica el mercado accesible.
- Ajustes: música/efectos on-off (AudioMixer), calidad gráfica.

### 7.4 Técnica

| Mejora | Beneficio |
|---|---|
| Separar `PlayerController` en `GameManager` (estado), `UIManager` (pantallas), `ScoreManager` | Código mantenible y testeable |
| **Object pooling** (`UnityEngine.Pool.ObjectPool`, Unity 2021+) para obstáculos y comida | Sin tirones por `Instantiate/Destroy` en móvil |
| **ScriptableObjects** para la configuración (velocidades, probabilidades) | Ajustar sin tocar código; compatible con Remote Config |
| **Nuevo Input System** | Táctil, mando y teclado con un solo sistema |
| **URP** + *baked lighting* | 60 FPS en gamas bajas, menor consumo de batería |
| **Addressables** | Descargar mundos/skins bajo demanda; APK más pequeño |
| **CI con GitHub Actions + GameCI** (`game-ci/unity-test-runner`, `game-ci/unity-builder`) | Tests y builds Android/WebGL automáticos en cada PR. Requiere guardar la licencia de Unity como *secret* del repo. |
| Escena de menú separada + escena de juego | Carga más clara, permite tienda/ajustes |
| Guardado con `JsonUtility`/PlayerPrefs cifrado o servidor si hay tablas online | Evitar trampas en récords |

---

## 8. Hoja de ruta propuesta

| Fase | Duración aprox. (tiempo parcial) | Entregable |
|---|---|---|
| **0. Limpieza** | 1 tarde | Revisar y fusionar `claude/repo-hygiene` → `claude/fix-gameplay-bugs` → `claude/mobile-features` |
| **1. Migración** | 1–3 días | Unity 6.3 LTS, paquetes actualizados, build Android que arranca en un móvil real |
| **2. Assets propios** | 1–2 semanas | Personaje, obstáculos, música y sonidos con licencia comercial |
| **3. Núcleo divertido** | 2–3 semanas | Doble salto/deslizar, monedas, 3 power-ups, pausa, Game Over completo |
| **4. Validación web** | 1 semana | Build WebGL en itch.io/CrazyGames, medir rejugadas y feedback |
| **5. Meta + monetización** | 2–4 semanas | Tienda, misiones diarias, anuncios recompensados, IAP quitar anuncios, analítica, consentimiento GDPR |
| **6. Lanzamiento Android** | 3–4 semanas (incluye 14 días de prueba cerrada) | Ficha de Play Store, política de privacidad, prueba cerrada 12 testers, producción |
| **7. Iteración** | Continuo | Remote Config, eventos, nuevos mundos; iOS si los datos acompañan |

---

## 9. Ramas creadas y cómo revisarlas

| Rama | Base | Contenido |
|---|---|---|
| `claude/unity-game-analysis-gxq7ow` | `main` | Este documento |
| `claude/repo-hygiene` | `main` | `.gitignore` y dejar de versionar logs/builds |
| `claude/fix-gameplay-bugs` | `main` | Corrección de bugs, `RunningWorker.asmdef`, tests reales |
| `claude/mobile-features` | `claude/fix-gameplay-bugs` | Táctil, dificultad, récords, ajustes de Android (incluye los arreglos) |

**Orden sugerido de fusión:** `repo-hygiene` → `fix-gameplay-bugs` → `mobile-features` → (después) la migración a Unity 6.3 en una rama nueva.

**Checklist al abrir en el Editor:**

1. `git checkout claude/mobile-features` y abrir con Unity 2020.3 (o ya con 6.3).
2. Consola sin errores de compilación.
3. Test Runner → EditMode → *Run All* (11 tests).
4. Jugar: Start → saltar con espacio y con clic → recoger hamburguesas (no deben empujarte) → morir una vez (una sola explosión) → Restart varias veces (el salto debe sentirse igual cada vez) → comprobar que "Best" se mantiene al reiniciar.
5. *File → Build Settings → Android*: comprobar que el *bundle id* y la orientación son los deseados.
