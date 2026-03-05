using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using NiceLabel.SDK;

namespace SimplePrintApp
{
    class SimplePrint
    {
        private const string PipeName = "SimplePrintPipe";

        // args: Array de parametros que se le pasan al ejecutable por cmd.
        // Orden real en el que lo emi: RUTA DE LA ETIQUETA, PRODUCTO, MARCA, ELABORACION, VENCIMIENTO, LOTE, PESO
        static void Main(string[] args)
        {
            bool createdNew;
            // Argumentos de new Mutex():
            // 1. initiallyOwned (true): Le dice al hilo que crea el Mutex que reclame su propiedad inmediatamente.
            // 2. name ("Global\\" + PipeName): Nombre unico en el sistema. El prefijo "Global\\" fuerza a que sea visible en todas las sesiones de windows.
            // 3. createdNew (out createdNew): Parametro de salida (out). El sistema guarda un 'true' aca si puede crear un Mutex nuevo, o 'false' si ya habia otro proceso ejecutandolo.
            using (Mutex mutex = new Mutex(true, "Global\\" + PipeName, out createdNew))
            {
                if (!createdNew)
                {
                    // ----- MODO CLIENTE ------
                    EnviarMensajeAlServidor(args);
                    return;
                }

                // ----- MODO SERVIDOR -------
                EjecutarBucleServidor();
            }
        }

        static void EnviarMensajeAlServidor(string[] args)
        {
            if (args.Length == 0) return;
            try
            {
                // Argumentos de new NamedPipeClientStream():
                // 1. serverName ("."): El punto indica que el servidor pipe es localhost.
                // 2. pipeName (PipeName): "SimplePrintPipe" a que tuberia nos conectamos.
                // 3. direction (PipeDirection.Out): Define que este cliente solo tiene permiso para enviar datos hacia afuera para recibir.
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))uera (al servidor), no 
                {
                    client.Connect(1000); //Tiempo max en milis que va a esperar para encontrar al servidor antes de tirar error.

                    using (StreamWriter writer = new StreamWriter(client))
                    {
                        // Use "|" para separar el array de argumentos (lo que le paso del cliente al servidor).
                        writer.WriteLine(string.Join("|", args));
                    }
                }
            }
            catch (Exception ex)
            {
                // Argumentos de File.AppendAllText():
                // 1. path ("print_errors.log"): Nombre/ruta del archivo. Si no existe, lo crea. Si existe, le agrega al final.
                // 2. contents (string.Format(...)): El texto a guardar.
                // Argumentos de string.Format():
                // 1. format ("{0} - Error Cliente: {1}\n"): plantilla. {0} y {1} son variables.
                // 2. arg0 (DateTime.Now): Fecha y hora actual que pisa al {0}.
                // 3. arg1 (ex.Message): El texto de la excepcion que pisa al {1}.
                File.AppendAllText("print_errors.log", string.Format("{0} - Error Cliente: {1}\n", DateTime.Now, ex.Message));
            }
        }

        static void EjecutarBucleServidor()
        {
            try
            {
                IPrintEngine engine = PrintEngineFactory.PrintEngine;
                engine.Initialize();

                while (true)
                {
                    using (NamedPipeServerStream server = new NamedPipeServerStream(PipeName, PipeDirection.In))
                    {
                        server.WaitForConnection();
                        using (StreamReader reader = new StreamReader(server))
                        {
                            string rawData = reader.ReadLine();
                            if (!string.IsNullOrEmpty(rawData))
                            {
                                string[] parsedArgs = rawData.Split('|');
                                ProcesarImpresion(engine, parsedArgs);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("print_errors.log", string.Format("{0} - Error Servidor: {1}\n", DateTime.Now, ex.Message));
            }
        }

        static void ProcesarImpresion(IPrintEngine engine, string[] args)
        {
            if (args.Length < 1) return;

            try
            {
                string rutaEtiqueta = args[0];

                using (ILabel label = engine.OpenLabel(rutaEtiqueta))
                {
                    int cantidadVariablesEnEtiqueta = label.Variables.Count;
                    for (int i = 1; i <= cantidadVariablesEnEtiqueta; i++)
                    {
                        string nombreVar = "Text_" + i; //nombre de la variable que se agrega en NiceLabel por defecto
                        var variable = label.Variables[nombreVar];

                        if (variable != null)
                        {
                            // args[1] -> Text_1, args[2] -> Text_2, etc.
                            if (args.Length > i) 
                            {
                                string valor = args[i];
                                variable.SetValue(string.IsNullOrEmpty(valor) ? " " : valor);
                            }
                            else
                            {
                                // Si no hay parametro, mando un espacio en blanco para evitar que el SDK deje algun campo sin definir
                                variable.SetValue(" ");
                            }
                        }
                    }
                    label.Print(1);
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("print_errors.log", string.Format("{0} - Error en Etiqueta: {1}\n", DateTime.Now, ex.Message));
            }
        }
    }
}