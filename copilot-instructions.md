# Menus QR: instrucciones del proyecto

Sistema web de pedidos y cobro para bares y cafeterías. Los comensales escanean un QR en la mesa, ven el menú, arman un pedido y lo envían; un mesero lo confirma. Yo (el desarrollador) lo ofrezco a distintos locales, cada uno con su diseño y funciones.

## Cómo quiero que trabajes

- Respondé en español rioplatense (voseo), directo, sin introducciones largas ni resúmenes finales obvios.
- Explicame el **por qué** paso a paso antes que dármelo memorizado.
- Si corregís código, mostrá solo el fragmento modificado, salvo que pida el archivo completo.
- Código limpio, semántico y accesible. **Sin librerías innecesarias**: preferí lo que ya trae .NET y JS/HTML/CSS nativo.
- Soy estudiante: si algo requiere un concepto que quizás no vi, nombralo y decime dónde aprenderlo gratis.

## Stack y decisiones tomadas

- **Backend:** C# / **.NET 10 (LTS)**, ASP.NET Core Web API con controllers.
- **Acceso a datos:** ADO.NET con **Npgsql** (sin ORM), patrón Repository con interfaces.
- **Base de datos:** PostgreSQL (Neon, plan gratuito para empezar). **Una BD por negocio**; el código es el mismo para todos.
- **Despliegue:** un despliegue por negocio, con sus propias variables de entorno. El único punto que sabe cómo conectarse es `IConexionFactory`.
- **Frontend:** HTML semántico + CSS + JS vanilla servido desde `wwwroot` de la misma API (un solo despliegue, sin CORS). Carrito en `localStorage`. Tema por local con variables CSS.
- **Hosting:** gratis para desarrollo y demos (Render con Docker, MonsterASP.NET); los hosts gratuitos se duermen, así que un cliente que paga necesita un plan pago.
- Las imágenes de productos **no** van en la BD: solo la URL.

## Configuración por negocio

Lo único que cambia entre locales es configuración (variables de entorno / `appsettings`):

```json
{
  "ConnectionStrings": { "Postgres": "Host=...;Database=...;Username=...;Password=...;SslMode=Require" },
  "Negocio": { "Nombre": "Café Luna", "Plan": "medio", "Funciones": ["stock", "asignacion_meseros", "dividir_igual"] }
}
```

Nunca subir secretos a Git (`appsettings.Development.json` en `.gitignore`; en producción, `ConnectionStrings__Postgres`).

## Planes y funciones

El plan define las funciones por defecto; `Negocio:Funciones` permite sumar o quitar a medida.

| Función (clave) | Básico | Medio | Premium |
|---|---|---|---|
| Menú QR (precio, descripción, imagen), llamar mesero, prelista, envío, confirmación del mesero, pedir cuenta, registrar método de pago | ✅ | ✅ | ✅ |
| `stock` (descuento al confirmar, "agotado" automático) | ❌ | ✅ | ✅ |
| `asignacion_meseros` (login, mesas asignadas, recaudado por mesero) | ❌ | ✅ | ✅ |
| `dividir_igual` (cuenta en partes iguales) | ❌ | ✅ | ✅ |
| `dividir_items` (por ítem, compartidos, propina, pago individual) | ❌ | ❌ | ✅ |
| `reportes_basicos` (más pedidos, total por método de pago) | ❌ | ✅ | ✅ |
| `reportes_eficiencia` (tiempos, horas pico, ranking de meseros, ticket promedio, CSV) | ❌ | ❌ | ✅ |
| `tiempo_real` (SignalR) | ❌ | ❌ | ✅ |
| `tema_completo` | ❌ | ✅ | ✅ (a medida) |

Todo lo que dependa de una función debe verificar el flag en el servidor, no solo ocultarlo en la interfaz.

## Estructura del proyecto

Un solo proyecto con carpetas (se separa en proyectos más adelante si hace falta):

```
MenusQR.Api/
├── Controllers/    *Controller.cs
├── Models/         entidades (records) y *Request (DTOs de entrada)
├── Repositories/   I*Repositorio.cs y *Repositorio.cs
├── Data/           IConexionFactory.cs, ConexionFactory.cs
├── Datos/          001_inicial.sql, 002_...sql (migraciones numeradas)
└── Program.cs
```

Flujo: `Controller → IRepositorio → Repositorio → Postgres`. El controller solo conoce la interfaz.

## Reglas de código

1. **Siempre parámetros** (`@id`) para valores. Solo se interpolan constantes propias (como la lista de columnas).
2. **Dinero en centavos enteros** (`int`/`long`), nunca `float`/`double`.
3. **Dos modelos por entidad:** el record de la entidad y un `*Request` con validaciones (`[Required]`, `[Range]`, `[StringLength]`). Nunca recibir la entidad directa desde HTTP (overposting).
4. Una conexión por operación (`await using var con = fabrica.Crear(); await con.OpenAsync(ct);`). Npgsql reutiliza conexiones desde su pool.
5. Todos los métodos asíncronos reciben `CancellationToken`.
6. Valores nulos de BD: `rd.IsDBNull(i) ? null : ...` al leer; al escribir, `value ?? DBNull.Value` (`AddWithValue` con `null` lanza excepción).
7. Las interfaces de repositorio **no exponen tipos de Npgsql**. Las operaciones con transacción multi-repositorio van por una *unidad de trabajo* (paso de pedidos).
8. Productos: se **desactivan** (`activo = false`), no se borran; el historial de ventas los referencia.
9. El servidor es la fuente de verdad: precios, stock y totales se calculan y validan en el servidor, nunca se confía en lo que manda el cliente.
10. Registro en DI: `IConexionFactory` singleton; repositorios scoped.

## Modelo de datos (esquema sin `negocio_id`; la BD es del negocio)

La fuente de verdad es `Datos/001_inicial.sql`. Tablas:

- `usuario` (nombre, email único, hash_password, rol: admin | mesero)
- `mesa` (numero único, **qr_token** fijo)
- `categoria` (nombre, orden), `producto` (categoria_id, nombre, descripcion, precio_centavos, imagen_url, **stock null = no se controla**, activo)
- `asignacion_mesa` (mesa_id, mesero_id, desde, hasta null = vigente)
- `sesion_mesa` (mesa_id, mesero_id, **token** emitido al escanear, estado: abierta | cuenta_solicitada | pagada | cancelada)
- `comensal` (sesion_id, alias)
- `pedido` (sesion_id, mesero_id, estado: enviado | confirmado | entregado | rechazado, creado_en, confirmado_en)
- `pedido_item` (pedido_id, producto_id, cantidad, **precio_unitario_centavos** copiado al pedir, nota)
- `item_reparto` (pedido_item_id, comensal_id, partes): para dividir la cuenta
- `llamado` (sesion_id, tipo: mesero | cuenta, creado_en, atendido_en)
- `pago` (sesion_id, comensal_id null, mesero_id, metodo: efectivo | debito | credito, monto_centavos, propina_centavos)
- `movimiento_stock` (producto_id, delta, motivo): auditoría de cada entrada/salida

Índices: `producto (activo)`, `pedido (sesion_id)`, `pago (creado_en)`.

## Flujos clave

- **QR:** el QR impreso es fijo (`mesa.qr_token`) e identifica la mesa. Al escanear se emite `sesion_mesa.token`, que autoriza las acciones de esa sesión. El filtro anti-abuso real es que el mesero confirma cada pedido.
- **Estados del pedido:** `enviado → confirmado → entregado` (o `rechazado`). Sesión: `abierta → cuenta_solicitada → pagada`.
- **Stock:** se descuenta **al confirmar**, no al enviar, dentro de una transacción junto con el cambio de estado (todo o nada). Descuento atómico:

```sql
update producto set stock = stock - @c
where id = @id and (stock is null or stock >= @c);
-- 0 filas afectadas = no alcanza el stock
```

  Hacer `select` y después `update` permite que dos meseros descuenten a la vez el mismo último producto.
- **Mesero y mesa:** cada venta se atribuye al mesero asignado en ese momento (`asignacion_mesa` con rango de fechas), así los reportes por mesero son correctos aunque roten.
- **Tiempo real:** empezar con *polling* cada ~5 s en el panel del mesero; migrar a SignalR (premium) cuando todo funcione.

## Cuenta dividida

Modos: partes iguales; por ítem (cada comensal marca lo suyo, los compartidos se reparten por `partes`); montos libres. Propina opcional, repartida proporcionalmente al subtotal de cada uno.

El redondeo se resuelve en centavos enteros repartiendo el resto:

```csharp
public static long[] Repartir(long totalCentavos, int[] partes)
{
    int suma = partes.Sum();
    var resultado = new long[partes.Length];
    long asignado = 0;

    for (int i = 0; i < partes.Length; i++)
    {
        resultado[i] = totalCentavos * partes[i] / suma; // división entera: trunca
        asignado += resultado[i];
    }

    long resto = totalCentavos - asignado; // siempre 0 <= resto < partes.Length
    for (int i = 0; resto > 0; i++, resto--) resultado[i]++;

    return resultado;
}
```

Casos borde a resolver:

- Ítems sin asignar: bloquear el cierre o repartirlos entre todos (decisión del local).
- Pedidos nuevos tras pedir la cuenta: bloquearlos o reabrir la sesión.
- Pagos simultáneos desde varios celulares: validar el saldo pendiente en una transacción con `select ... for update` sobre la sesión, para que dos pagos no sumen más que el total.
- Cada `pago` lleva su `comensal_id` y su método (se permiten métodos mixtos y pagos parciales). La sesión pasa a `pagada` cuando los pagos cubren el total.

## Seguridad

- Contraseñas con hash (PBKDF2/BCrypt), nunca en claro.
- Roles verificados en cada endpoint administrativo. Los endpoints de escritura de catálogo **no deben desplegarse sin autenticación**.
- Tokens de mesa/sesión aleatorios con `RandomNumberGenerator`.
- Los flags de plan se validan en el servidor.

## Hoja de ruta (un chat por paso)

| # | Paso | Estado |
|---|---|---|
| 1 | Acceso a datos: esquema, `ConexionFactory`, repositorios, controllers | **En curso** (hecho `Producto`; faltan `Categoria`, `Mesa`, `Usuario`) |
| 2 | Configuración por negocio y flags por plan | Pendiente |
| 3 | Login de staff (hash, cookie/JWT, roles) | Pendiente |
| 4 | Menú público + CRUD admin | Pendiente |
| 5 | Mesas, QR, sesiones | Pendiente |
| 6 | Pedidos, confirmación, stock transaccional (unidad de trabajo) | Pendiente |
| 7 | Llamados y panel del mesero (polling) | Pendiente |
| 8 | Cuenta, pagos y cuenta dividida | Pendiente |
| 9 | Reportes (`GROUP BY`) | Pendiente |
| 10 | Frontend por vistas, tema por variables CSS, accesibilidad | Pendiente |
| 11 | Despliegue (Docker, variables de entorno) | Pendiente |
| 12 | Tiempo real con SignalR (premium) | Pendiente |

## Reportes previstos

Productos más pedidos (`SUM(cantidad)`), recaudado por mesero y por método de pago, ventas por franja horaria, tiempo promedio entre `enviado` y `confirmado`, ticket promedio.
