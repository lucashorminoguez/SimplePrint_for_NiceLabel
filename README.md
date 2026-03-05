# SimplePrint - NiceLabel SDK Service

Servidor de impresión ligero desarrollado en C# para la automatización de etiquetas utilizando el **SDK .NET de NiceLabel** (Compatible con versiones 2017 y 10).

## Arquitectura
El sistema utiliza un modelo de **Instancia Única** mediante un Mutex Global y comunicación por **Named Pipes** (IPC). 

- **Modo Servidor:** La primera instancia inicializa el motor de NiceLabel (`IPrintEngine`) y permanece en segundo plano escuchando peticiones.
- **Modo Cliente:** Si el servidor ya está activo, cualquier nueva ejecución actúa como cliente, envía los parámetros de impresión al servidor y se cierra inmediatamente. Esto optimiza los tiempos al no tener que inicializar el SDK en cada impresión.

## Requisitos
- **NiceLabel SDK.NET** instalado y licenciado.
- Referencia a `SDK.NET.Interface.dll`.
- .NET Framework 4.0 o superior.

## Compilar
Para compilar desde la terminal de Windows sin necesidad de Visual Studio:

```batch
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /reference:"SDK.NET.Interface.dll" /out:SimplePrint.exe SimplePrint.cs
```

## Configuración de Etiquetas (.nlbl)
Para que el mapeo de datos sea automático, las variables dentro del diseño de NiceLabel deben ser de tipo **Texto** y seguir la nomenclatura:
- `Text_1`
- `Text_2`
- `Text_3` (y así sucesivamente...)

## Uso
El ejecutable debe iniciarse al arranque del sistema para quedar como servidor. Para imprimir, se llama desde CMD o cualquier aplicación externa:

SimplePrint.exe "C:\Ruta\TuEtiqueta.nlbl" "Dato_Variable_1" "Dato_Variable_2"

### Parámetros:
1. `args[0]`: Ruta absoluta al archivo `.nlbl`.
2. `args[1...n]`: Valores que se asignarán a `Text_1`, `Text_2`, etc.

---

## Documentación de Funciones

### `Main`
Punto de entrada. Utiliza un `Mutex` con prefijo `Global\\` para distinguir entre el modo servidor y cliente en cualquier sesión de usuario.

### `EjecutarBucleServidor`
Inicializa el motor de impresión y mantiene un bucle abierto esperando conexiones en el pipe `SiscodPrintingPipe`.

### `EnviarMensajeAlServidor`
Se ejecuta en modo cliente. Conecta al pipe existente y envía los argumentos de la línea de comandos unidos por el caracter pipe (`|`).

### `ProcesarImpresion`
Recibe los datos, abre la etiqueta, busca dinámicamente las variables `Text_i` y asigna los valores correspondientes. Si un valor no es enviado, limpia la variable con un espacio en blanco para evitar impresiones con datos basura.

---

## Troubleshooting (Log de Errores)
Si ocurre algún fallo, el programa genera o actualiza el archivo `print_errors.log` en el directorio raíz.

| Error | Causa | Solución |
| :--- | :--- | :--- |
| **Error Cliente** | El proceso servidor no está corriendo. | Reiniciar `SimplePrint.exe` para que tome el rol de servidor. |
| **Error Servidor** | Fallo al inicializar el SDK o falta de licencia. | Verificar que el SDK.NET esté correctamente activado. |
| **Error en Etiqueta** | Ruta de archivo inválida o variables mal nombradas. | Verificar que el archivo existe y las variables se llamen `Text_N`. |

---