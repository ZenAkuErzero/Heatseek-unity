using System.Collections.Generic;

/// <summary>Genera una matriz QR byte-mode versión 1-L, suficiente para códigos breves de vinculación.</summary>
namespace ProyectoHeatseek.Core
{
public static class GeneradorQRLocal
{
    private const int Lado = 21;

    public static bool[,] Crear(string contenido)
    {
        var bits = new List<bool>();
        AgregarBits(bits, 0x4, 4); // Indicador de modo byte.
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(contenido ?? string.Empty);
        if (bytes.Length > 17) throw new System.ArgumentException("El QR local admite hasta 17 bytes.", nameof(contenido));
        AgregarBits(bits, bytes.Length, 8);
        foreach (byte b in bytes) AgregarBits(bits, b, 8);
        int capacidad = 19 * 8;
        for (int i = 0; i < 4 && bits.Count < capacidad; i++) bits.Add(false);
        while (bits.Count % 8 != 0) bits.Add(false);
        var datos = new List<byte>();
        for (int i = 0; i < bits.Count; i += 8)
        {
            int valor = 0;
            for (int j = 0; j < 8; j++) valor = (valor << 1) | (bits[i + j] ? 1 : 0);
            datos.Add((byte)valor);
        }
        byte[] rellenos = { 0xEC, 0x11 };
        int relleno = 0;
        while (datos.Count < 19) datos.Add(rellenos[relleno++ % 2]);
        byte[] ecc = CalcularEcc(datos.ToArray(), 7);
        var flujo = new List<bool>(208);
        foreach (byte b in datos) AgregarBits(flujo, b, 8);
        foreach (byte b in ecc) AgregarBits(flujo, b, 8);
        bool[,] funcion = new bool[Lado, Lado];
        bool[,] modulos = new bool[Lado, Lado];
        DibujarBuscador(funcion, modulos, 0, 0);
        DibujarBuscador(funcion, modulos, Lado - 7, 0);
        DibujarBuscador(funcion, modulos, 0, Lado - 7);
        for (int i = 8; i < Lado - 8; i++)
        {
            EstablecerFuncion(funcion, modulos, 6, i, i % 2 == 0);
            EstablecerFuncion(funcion, modulos, i, 6, i % 2 == 0);
        }
        EstablecerFuncion(funcion, modulos, 8, 13, true); // Módulo oscuro obligatorio de la versión 1.
        DibujarDatos(funcion, modulos, flujo);
        DibujarFormato(funcion, modulos, mask: 0);
        return (bool[,])modulos.Clone();
    }

    private static void DibujarBuscador(bool[,] funcion, bool[,] modulos, int inicioX, int inicioY)
    {
        for (int dy = -1; dy <= 7; dy++)
        for (int dx = -1; dx <= 7; dx++)
        {
            int x = inicioX + dx, y = inicioY + dy;
            if (x < 0 || y < 0 || x >= Lado || y >= Lado) continue;
            bool dentro = dx >= 0 && dx <= 6 && dy >= 0 && dy <= 6;
            int borde = System.Math.Max(System.Math.Abs(dx - 3), System.Math.Abs(dy - 3));
            EstablecerFuncion(funcion, modulos, x, y, dentro && (borde == 3 || borde <= 1));
        }
    }

    private static void DibujarDatos(bool[,] funcion, bool[,] modulos, List<bool> bits)
    {
        int indice = 0;
        bool haciaArriba = true;
        for (int derecha = Lado - 1; derecha >= 1; derecha -= 2)
        {
            if (derecha == 6) derecha = 5;
            for (int paso = 0; paso < Lado; paso++)
            {
                int y = haciaArriba ? Lado - 1 - paso : paso;
                for (int dx = 0; dx < 2; dx++)
                {
                    int x = derecha - dx;
                    if (funcion[x, y]) continue;
                    bool valor = indice < bits.Count && bits[indice++];
                    if ((x + y) % 2 == 0) valor = !valor; // Máscara 0.
                    modulos[x, y] = valor;
                }
            }
            haciaArriba = !haciaArriba;
        }
    }

    private static void DibujarFormato(bool[,] funcion, bool[,] modulos, int mask)
    {
        int datosFormato = (1 << 3) | mask; // Nivel L = 01.
        int residuo = datosFormato;
        for (int i = 0; i < 10; i++) residuo = (residuo << 1) ^ (((residuo >> 9) & 1) * 0x537);
        int formato = ((datosFormato << 10) | residuo) ^ 0x5412;
        bool Bit(int indice) => ((formato >> indice) & 1) != 0;
        for (int i = 0; i <= 5; i++) EstablecerFuncion(funcion, modulos, 8, i, Bit(i));
        EstablecerFuncion(funcion, modulos, 8, 7, Bit(6));
        EstablecerFuncion(funcion, modulos, 8, 8, Bit(7));
        EstablecerFuncion(funcion, modulos, 7, 8, Bit(8));
        for (int i = 9; i < 15; i++) EstablecerFuncion(funcion, modulos, 14 - i, 8, Bit(i));
        for (int i = 0; i < 8; i++) EstablecerFuncion(funcion, modulos, Lado - 1 - i, 8, Bit(i));
        for (int i = 8; i < 15; i++) EstablecerFuncion(funcion, modulos, 8, Lado - 15 + i, Bit(i));
    }

    private static void EstablecerFuncion(bool[,] funcion, bool[,] modulos, int x, int y, bool oscuro)
    {
        modulos[x, y] = oscuro;
        funcion[x, y] = true;
    }

    private static void AgregarBits(List<bool> destino, int valor, int cantidad)
    {
        for (int i = cantidad - 1; i >= 0; i--) destino.Add(((valor >> i) & 1) != 0);
    }

    private static byte[] CalcularEcc(byte[] datos, int grado)
    {
        byte[] divisor = new byte[grado];
        divisor[grado - 1] = 1;
        byte raiz = 1;
        for (int i = 0; i < grado; i++)
        {
            for (int j = 0; j < grado; j++)
            {
                divisor[j] = Multiplicar(divisor[j], raiz);
                if (j + 1 < grado) divisor[j] ^= divisor[j + 1];
            }
            raiz = Multiplicar(raiz, 2);
        }
        byte[] resultado = new byte[grado];
        foreach (byte valor in datos)
        {
            byte factor = (byte)(valor ^ resultado[0]);
            System.Array.Copy(resultado, 1, resultado, 0, grado - 1);
            resultado[grado - 1] = 0;
            for (int i = 0; i < grado; i++) resultado[i] ^= Multiplicar(divisor[i], factor);
        }
        return resultado;
    }

    private static byte Multiplicar(byte x, byte y)
    {
        int a = x, b = y, producto = 0;
        while (b != 0)
        {
            if ((b & 1) != 0) producto ^= a;
            a <<= 1;
            if ((a & 0x100) != 0) a ^= 0x11D;
            b >>= 1;
        }
        return (byte)producto;
    }
}
}



