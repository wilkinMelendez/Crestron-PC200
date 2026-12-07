# Crestron Home UI Card Driver — Crestron PC-200

Driver tipo **Crestron Home Extension (`AExtensionDevice` / RAD SDK V1)** que agrega un **Card / Tile interactivo** en las pantallas táctiles y la app de **Crestron Home** para visualizar y controlar un **Crestron PC-200** (Power Conditioner & Controller de 8 tomas / 3 bancos controlables).

> **¿Por qué existe este driver?**  
> Crestron Home soporta el **PC-200** de forma nativa para automatizaciones (vía CIP/Cresnet), pero no muestra un Card interactivo en la pantalla del usuario. Este driver crea el Card/Tile visual y se enlaza directamente al PC-200 nativo mediante **Actions & Events** de Crestron Home (funciona tanto con PC-200 conectado por Ethernet como por Cresnet, sin necesidad de credenciales web).

## Características

- **Room Tile / Card en pantalla**:
  - Ícono dinámico (`On` / `Off` / `Alerta`) y resumen en vivo (`3/3 Banks On`, `2/3 Banks On`, `All Off` o `Fault: ...`).
  - Al tocar el Card abre la página de control (evitando apagados accidentales del rack).
- **Control individual de los 3 bancos (`Delayed On 1–3`)**:
  - Nombres personalizables por banco desde Configure Pro (ej. *Amplificador*, *Router / Red*, *Apple TV*).
  - Switch **On / Off** individual + botón **Power Cycle** con diálogo de confirmación por banco.
- **Controles maestros**:
  - **Encender Todo**, **Apagar Todo** (con confirmación) y **Reiniciar Todo** (con confirmación).
- **Sincronización sin bucles**:
  - Operaciones dedicadas `Sync Bank 1/2/3 State (Feedback Only)` para reflejar el estado real del PC-200 en el Card sin volver a disparar comandos.
  - Banner de estado de protección / fallas (`Set Fault Status` / `Clear Fault Status`).
- **Multi-idioma**: Español (`es-ES`) e Inglés (`en-US`).

## Compilar y generar el `.pkg`

```bash
dotnet build src/Extension_Crestron_PC200_Card/Extension_Crestron_PC200_Card.csproj -c Release
```

Paquete generado:
```text
src/Extension_Crestron_PC200_Card/bin/Release/net472/Extension_Crestron_PC200_Card.pkg
```

## Ejecutar pruebas

```bash
dotnet test CrestronPC200Card.sln
```

## Instalación y enlace en Crestron Home (Configure Pro)

1. Copia `Extension_Crestron_PC200_Card.pkg` al procesador en:
   ```text
   \User\ThirdPartyDrivers\Import
   ```
2. En **Configure Pro** → **Pair Devices** → **Drivers** → **Outlet** → **Crestron** → **PC-200 Card**:
   - Agrégalo a la habitación deseada (por ejemplo *Equipment Room* o *Cine en Casa*).
   - Configura los nombres personalizados de cada banco (`Bank1Name`, `Bank2Name`, `Bank3Name`, `SwitchedBankLabel`).
3. En **Actions & Events**, enlaza los eventos del **PC-200 Card** a las acciones del **PC-200 nativo**:
   - `Bank 1 Turn On Requested` → PC-200 `Outlet Bank 1 On`
   - `Bank 1 Turn Off Requested` → PC-200 `Outlet Bank 1 Off`
   - `Bank 1 Power Cycle Requested` → PC-200 `Cycle Outlet Bank 1`
   - *(Repite para Banco 2 y Banco 3).*
4. *(Opcional — Feedback real)*: enlaza los eventos del **PC-200 nativo** (cuando un banco cambia de estado o ocurre una falla) a las acciones `Sync Bank 1/2/3 State (Feedback Only)` y `Set Fault Status` del **PC-200 Card**.
