# Olive Rush — Resumen Final de Integración y Mapa del Proyecto

Documento final de la unificación del equipo (**Fernando, Nicolás, Ricardo, Andrés y Alejandro**) para la Game Jam.

---

## 1. Mapa del proyecto (dónde está cada cosa)

| Módulo / Responsable | Rutas en `Assets/` | Qué hace |
|---|---|---|
| **Jugador y Controles** *(Fernando)* | `Scripts/Player.cs`, `CameraPlayer.cs`, `PivotCamera.cs`, `Item.cs`, `Player/Player.inputactions`, `Data/` | Movimiento (`WASD` + `Shift` + `Espacio`), cámara en primera/tercera persona (`Sensibilidad` configurable), raycast de interacción (`Interactuable`). |
| **Olivos y Recolección** *(Nicolás)* | `Scripts/OliveSystem/OliveTree.cs`, `TreeRegrowth.cs`, `HarvestSystem.cs`, `OliveSystemAutoBootstrap.cs`, `Aceituna.fbx`, `Resources/Aceituna.prefab` | 71 olivos con stock inicial variable (6–15, máx. 30), regeneración periódica (3 aceitunas cada 10 s), recolección manual (3–5) y con herramientas (6–10 con cooldown), aceitunas 3D en ramas y collider vertical en el tronco. |
| **Almazara y Producción** *(Ricardo)* | `Scripts/Production/OilMill.cs`, `ProductionManager.cs`, `OilStorage.cs`, `MillInteraction.cs` | Depósito de aceitunas en el **Molino** (5 aceitunas → 1 aceite cada 30 s), almacenamiento y recogida de aceite en los **Barriles** laterales. |
| **Economía, Tienda y Menús** *(Andrés)* | `Scripts/Economy/MoneyManager.cs`, `SellZone.cs`, `Shop.cs`, `ShopUI.cs`, `ShopItemUI.cs`, `HUDManager.cs`, `PauseMenu.cs` | Gestión de dinero (`€`), venta de aceite (20 €/botella) y compra de herramientas/mejoras. |
| **Integración, HUD y Menú Inicial** *(Compartido)* | `Scripts/Inventory.cs`, `Scripts/ItemData.cs`, `Scripts/Shared/GameTypes.cs`, `GameLoopController.cs`, `InteractionPoint.cs`, `MainMenuController.cs` | Inventario unificado, bucle completo jugable, HUD con iconos propios, hotbar de 4 herramientas 3D en mano, menú inicial en `MenuCanvas` y pausa con acceso a Ajustes. |
| **Arte, Iconos y Prefabs** *(Alejandro / Equipo)* | `Arts/`, `Arts/Tools/`, `Resources/`, `Map/` | Fondo del menú (`RenderBackground.png`), iconos (`RenderAceituna`, `RenderBotella`, `RenderMano`, `RenderPalo`, `RenderRastrillo`, `RenderareadorMetal`) y prefabs 3D (`Aceituna`, `Vara`, `Rastrillo`, `VaraMejorada`). |

---

## 2. Resumen de todo lo unificado y mejorado

1. **Unificación de scripts y datos:**
   - **`Inventory.cs`**: fusionadas las versiones de Fernando, Andrés y Ricardo en un único script (hotbar, `onInventoryChanged`, `GetQuantity`/`GetCount`, `RemoveObject`, `RemoveUpTo`, `HasTool`, capacidad compartida).
   - **`ItemData.cs` y recursos**: unificados en `nameId = "aceituna"` y `"botella_aceite"` (`size = 1`), con `price` y `olivesPerHarvest`.
2. **Colisiones y escenario (`SampleScene`):**
   - **Olivos:** `CapsuleCollider` alto en el tronco (hay que rodearlo sin poder saltarlo) y `Aceituna.prefab` pegadas a las ramas.
   - **Almazara y Tienda:** `MeshCollider` sólidos pegados a la geometría de `Alamazara`, `Alamazara.001` y `Tienda`.
   - **Decoración:** `Quad_group` sin colliders (no bloquea el paso), cubo de pruebas `"Object"` eliminado al iniciar, botellas centradas en el mostrador de la Tienda y expositor exterior de madera con las 3 herramientas inclinadas hacia la tienda.
3. **Interacciones separadas por objeto (`InteractionPoint`):**
   - **Molino entero** (`[E]`): depositar aceitunas y ver barra de producción.
   - **Barriles laterales** (`[E]`): recoger aceite listo.
   - **Mostrador de Tienda** (`[E]`): vender aceite y comprar mejoras (**Vara 40 €**, **Rastrillo 60 € +20 cesta**, **Vareador Metal 90 € velocidad x2**, **Molino Mejorado 80 € velocidad x2**).
4. **HUD, Hotbar 3D, Menú Inicial y Pausa:**
   - **HUD compacto** con dinero, iconos grandes de aceituna y botella, barra de cesta y tarjeta de olivo al mirarlo.
   - **Hotbar inferior de 4 huecos** (`1–4` o rueda del ratón): Manos, Vara, Rastrillo y Vareador con sus iconos PNG y **modelo 3D en mano** con animación de golpe.
   - **Menú Inicial (`MenuCanvas`)**: `MainPanel` (`Iniciar juego`, `Ajustes`, `Salir`) + `SettingsPanel` (`Volumen`, `Sensibilidad`, `Calidad` en `TMP_Dropdown`, `PantallaCompleta` en `Toggle`, `Volver`) guardado en `PlayerPrefs`.
   - **Menú de Pausa (`Esc`)**: botones con paleta mediterránea (`Reanudar`, `Ajustes` abriendo `SettingsPanel`, `Menú Principal`).
   - **Listo para Build `.exe`:** todos los prefabs 3D y los 6 iconos `.png` del HUD están copiados en `Assets/Resources/`.

---

## 3. Puntos de control en Git (para volver atrás si hace falta)

- `8fa9e40` — Rama `Nicolas` antes del merge con Fernando.
- `c6edad7` — Justo tras el merge con `origin/Fernando` (antes de integrar Almazara, Economía y Menú).

```powershell
# Ver historial reciente
git log --oneline -10

# Volver a un commit concreto (con Unity cerrado)
git reset --hard c6edad7
```
