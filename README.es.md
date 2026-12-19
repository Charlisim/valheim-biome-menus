# Valheim Biome Menus

[English](README.md)

Mod de BepInEx para Valheim que ordena y filtra los menús de crafteo por bioma y añade un filtro por estación al menú de construcción. Solo cambia la interfaz. No toca recetas, objetos ni lógica del juego.

El mod es opcional en los dos lados. Quien no lo tenga puede entrar a un servidor que sí lo tenga, y puedes usarlo en un servidor que no lo tenga.

Probado con Valheim 1.0.32 y BepInExPack Valheim 5.4.23.

<p>
  <img src="docs/images/cauldron.webp" width="32%" alt="El caldero filtrado por Llanuras, con la línea de estadísticas bajo cada comida">
  <img src="docs/images/prep-table.webp" width="32%" alt="Mesa de preparación: todas las recetas, ordenadas por bioma y después por vida">
  <img src="docs/images/mead-ketill.webp" width="32%" alt="Caldero de hidromiel filtrado por Llanuras">
</p>

El caldero filtrado por Llanuras, con la línea de estadísticas bajo cada comida. Mesa de preparación: todas las recetas, ordenadas por bioma y después por vida. Caldero de hidromiel filtrado por Llanuras.

![Menú de construcción: un botón por estación y el nivel que da cada mejora](docs/images/build-menu.webp)

Menú de construcción: un botón por estación y el nivel que da cada mejora.

Las capturas son de la versión 1.1.1. Desde la 1.2.0 los textos de los botones usan los nombres del propio juego.

## Qué hace

**Menú de crafteo, en todas las estaciones**

- Una fila de botones de filtro sobre la lista de recetas: Mostrar todo, Praderas, Bosque negro, Pantano, Montaña, Llanuras, Tierras Nubladas, Tierra de Ceniza, Norte profundo.
- Las recetas se ordenan por bioma, en orden de progresión.
- El bioma de una receta es el de su ingrediente más avanzado.

**Estaciones de cocina**

- Un botón cambia el orden dentro de cada bioma: vida, aguante o eitr.
- Cada comida muestra vida, aguante, eitr y duración en una segunda línea.

**Menú de construcción**

- En el menú de construcción, la categoría **Fabricación** tiene una fila de botones sobre las piezas, uno por estación: Banco de trabajo, Caldero, Forja, Mesa de artesanía, Forja negra, Mesa de galdr y Varios.
- Cada mejora de estación muestra el nivel que da, en su icono y junto a su nombre.

Al escribir en el buscador el juego quita la categoría, así que la barra se oculta mientras buscas. La barra se usa con el ratón; con mando no se puede llegar a ella.

Valheim no asigna un nivel fijo a cada mejora. Cada mejora suma un nivel a su estación. El número que se muestra es la posición de la mejora en el orden del menú del juego, más uno. No es el nivel de la estación que tienes al lado.

## Instalar

### Con un gestor de mods

En r2modman o Thunderstore Mod Manager, abre Settings, elige **Import local mod** y selecciona el archivo `BiomeMenus-x.y.z.zip` de la [página de versiones](../../releases).

### A mano

1. Instala [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).
2. Copia `BiomeMenus.dll` en `BepInEx/plugins/` dentro de la carpeta de Valheim.
3. Abre el juego.

### Abrir el juego con BepInEx desde Steam

Los gestores de mods lo hacen solos. Con la instalación a mano depende del sistema:

- **Windows.** No hay que configurar nada. Abre Valheim desde Steam como siempre y BepInEx se carga con él.
- **Linux y Steam Deck.** La versión nativa del juego necesita un parámetro de lanzamiento:
  1. Da permiso de ejecución al lanzador que trae BepInExPack. En la carpeta de Valheim, ejecuta `chmod u+x start_game_bepinex.sh`.
  2. En Steam, haz clic derecho en Valheim y abre **Propiedades**.
  3. En **General**, escribe en **Parámetros de lanzamiento**: `./start_game_bepinex.sh %command%`.
  4. Abre el juego desde Steam.

  Esa línea se escribe en Steam, no en una terminal: `%command%` solo tiene sentido para Steam.

  `start_game_bepinex.sh` no forma parte de este mod ni de este repositorio, y Valheim sin mods no lo trae. Viene con BepInExPack Valheim y queda en la raíz de la carpeta de Valheim al instalar BepInEx, junto a la carpeta `BepInEx`. Si no está, BepInEx todavía no está instalado ahí.

Para comprobar que ha funcionado, abre `BepInEx/LogOutput.log` en la carpeta de Valheim después de arrancar el juego. Debe tener una línea con `Loading [BiomeMenus`.

Para volver a jugar sin mods, borra el parámetro de lanzamiento en Linux, o quita el mod de `BepInEx/plugins/`.

### En un servidor dedicado (opcional)

Copia el mismo `BiomeMenus.dll` en `BepInEx/plugins/` del servidor y reinícialo. El servidor envía entonces sus tablas de biomas a cada cliente que tenga el mod, y todos los jugadores ven los mismos biomas. A los clientes sin el mod no se les expulsa ni notan nada.

Si el servidor no tiene el mod, cada cliente usa su propio archivo de configuración.

### Consolas y crossplay

Los jugadores de Xbox y otras consolas no pueden instalar mods. Pueden entrar igualmente a un servidor que use este mod y jugar con normalidad.

## Configurar

El archivo es `BepInEx/config/com.foodmod.biomefoodmenu.cfg`. El juego lo crea en el primer arranque. Los nombres de secciones y claves están en inglés.

| Sección | Qué contiene | Se sincroniza desde el servidor |
| --- | --- | --- |
| `1 - Server` | `LockConfiguration`: solo los administradores cambian los valores sincronizados. | Sí |
| `2 - Materials by biome` | Una lista de nombres de prefab por bioma. | Sí |
| `3 - Recipe settings` | `ForcedBiome` fuerza el bioma de una receta, por ejemplo `BoarJerky:BlackForest`. `AllStations` activa el menú en todas las estaciones. `ExtraStations` y `ExcludedStations` añaden o quitan estaciones. | Sí |
| `4 - Interface` | Columnas, tamaños, orden inicial, opciones del menú de construcción y textos propios opcionales para los botones. | No |
| `5 - Debug` | `DumpData` escribe un informe con cada receta y su bioma calculado. | No |

Un ingrediente que a su vez se cocina, se funde o se craftea hereda el bioma de sus propios ingredientes, así que solo hay que listar las materias primas.

Los archivos de configuración de las versiones hasta la 1.1.1 usaban nombres de secciones y claves en español. Se convierten solos en el primer arranque y conservan sus valores.

### Idioma

Los textos de los botones siguen el idioma del juego. Los nombres de biomas, estadísticas y estaciones salen de las traducciones del propio juego, así que funcionan en todos los idiomas que el juego admite. Las palabras "Orden" y "nv." están traducidas a inglés, español, francés, alemán, italiano y portugués, y quedan en inglés en el resto.

Para usar tus propios textos, rellena `FilterLabels`, `SortLabels` o `BuildLabels` en la sección `4 - Interface`.

### Contenido de otros mods

Las recetas de otros mods aparecen en el primer botón de filtro, que lo muestra todo. Para darles bioma, añade sus materiales a las listas de la sección 2. Pon `DumpData = true` y abre el juego una vez para obtener `BepInEx/config/BiomeMenus.research.txt`, que lista cada material que aún no tiene bioma.

## Compatibilidad

- El mod parchea `InventoryGui.UpdateRecipeList`, `ByUsagePieceList.GetAvailablePiecesWithTag`, `BuildUi.UpdatePieceButtons`, `BuildUiPieceButton.Setup` y `Hud.SetupPieceInfo`. Puede chocar con mods que reconstruyan los menús de crafteo o de construcción.
- Si un parche falla, el mod registra el error y deja el menú original como estaba.
- ServerSync funciona en modo opcional y sin versión mínima, así que una diferencia de versión entre cliente y servidor nunca bloquea la conexión.

## Compilar

Necesitas el SDK de .NET 8 o posterior y una instalación de Valheim con BepInEx.

```bash
dotnet build -c Release -p:GamePath=/ruta/a/steamapps/common/Valheim
```

El resultado es `build/BiomeMenus.dll`, con ServerSync fundido dentro. Para no pasar `GamePath` cada vez, copia `Environment.props.example` a `Environment.props` y edita la ruta, o define la variable de entorno `VALHEIM_INSTALL`.

Para generar el zip de la versión:

```bash
scripts/package.sh
```

## Cómo funciona

`InventoryGui.UpdateRecipeList` crea un elemento por receta y después ordena la lista. Un prefijo quita las recetas que el filtro activo oculta. Un postfijo reordena los elementos por bioma y los coloca.

En el menú de construcción, `ByUsagePieceList.GetAvailablePiecesWithTag` devuelve las piezas de la categoría elegida. Un postfijo quita de la categoría de fabricación las piezas que no son de la estación elegida. Solo tienen botón las estaciones con mejoras. El resto va en **Varios**.

## Créditos

- [ServerSync](https://github.com/blaxxun-boop/ServerSync) de blaxxun, para la sincronización de la configuración.
- [BepInEx](https://github.com/BepInEx/BepInEx) y [HarmonyX](https://github.com/BepInEx/HarmonyX).

Este proyecto no está afiliado a Iron Gate Studio ni a Coffee Stain Publishing.

## Licencia

[MIT](LICENSE). Los avisos de terceros están en [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
