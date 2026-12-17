using System.Collections.Generic;
using NUnit.Framework;
using HeatSeek.Resources;
using ProyectoHeatseek.Core;

public sealed class PruebasHeatseekTests
{
    // Aceptación: el visor solo revela plantas críticas dentro del radio configurado.
    [Test]
    public void EscanerMovil_RevelaSoloFocosDentroDelRadio()
    {
        var escaner = new EscanerMovil(2f, 0.7f);
        var plantas = new List<LecturaPlantaMovil>
        {
            new LecturaPlantaMovil("cerca", new Punto2D(1f, 0f), 0.8f),
            new LecturaPlantaMovil("estresLeve", new Punto2D(0.5f, 0f), 0.4f),
            new LecturaPlantaMovil("lejos", new Punto2D(4f, 0f), 0.95f)
        };

        List<FocoEstresMovil> focos = escaner.RevelarFocos(new Punto2D(0f, 0f), plantas);

        Assert.AreEqual(1, focos.Count);
        Assert.AreEqual("cerca", focos[0].Id);
    }

    // Aceptación: no se produce antes del intervalo y sí al completar los 10 segundos.
    [Test]
    public void CentroProcesamiento_GeneraAlCompletarIntervalo()
    {
        var parametros = CentroProcesamientoParametros.PorDefecto;
        var centro = new CentroProcesamientoManager(parametros);
        float generado = 0f;
        centro.OnCreditosGenerados += cantidad => generado += cantidad;

        centro.ActualizarCiclo(9.99f);
        Assert.AreEqual(0f, generado, 0.001f);
        centro.ActualizarCiclo(0.01f);
        Assert.AreEqual(5f, generado, 0.001f);
    }

    // Aceptación: retirar la energía detiene el ciclo y cambia el estado visual.
    [Test]
    public void CentroProcesamiento_SinEnergiaNoGenera()
    {
        var centro = new CentroProcesamientoManager(CentroProcesamientoParametros.PorDefecto);
        float generado = 0f;
        centro.OnCreditosGenerados += cantidad => generado += cantidad;
        centro.ActualizarCiclo(12f, siloLleno: false, tieneEnergia: false);

        Assert.AreEqual(EstadoCentroProcesamiento.SinEnergia, centro.EstadoActual);
        Assert.AreEqual(0f, generado, 0.001f);
    }

    // Aceptación: el reciclaje devuelve exactamente la mitad de ambos costes.
    [Test]
    public void EstacionBase_ReembolsoMitadExacta()
    {
        var manager = new ReciclajeManager();
        var reembolso = manager.CalcularReembolsoDual(31f, 19f);
        Assert.AreEqual(15.5f, reembolso.reembolsoAgua, 0.001f);
        Assert.AreEqual(9.5f, reembolso.reembolsoEnergia, 0.001f);
    }

    // Aceptación: la severidad usa límites ordenados de saludable, alerta y crítico.
    [Test]
    public void SensorEHC_ClasificaLosTresNiveles()
    {
        Assert.AreEqual(SeveridadEHC.Saludable, SensorEHC.Clasificar(0.2f));
        Assert.AreEqual(SeveridadEHC.Alerta, SensorEHC.Clasificar(0.5f));
        Assert.AreEqual(SeveridadEHC.Critico, SensorEHC.Clasificar(0.8f));
    }

    // Aceptación: el gasto no puede dejar saldos negativos y un reembolso aplica su porcentaje.
    [Test]
    public void Creditos_CompraYReembolsoRespetanLosSaldos()
    {
        var reglas = new ResourceRules { initialWater = 100f, waterCapacity = 200f, initialEnergy = 50f, energyCapacity = 100f };
        var modelo = new ResourceModel(reglas);
        Assert.AreEqual(SpendResult.Ok, modelo.Spend(30f, 10f, out _, out _));
        var reembolso = modelo.ApplyRefund(30f, 10f);
        Assert.AreEqual(15f, reembolso.water, 0.001f);
        Assert.AreEqual(5f, reembolso.energy, 0.001f);
        Assert.AreEqual(85f, modelo.Water, 0.001f);
        Assert.AreEqual(45f, modelo.Energy, 0.001f);
    }
    // Aceptación: el enlace de emparejamiento se codifica como una matriz QR versión 1.
    [Test]
    public void GeneradorQR_CreaMatrizEscaneableDe21Por21()
    {
        bool[,] matriz = GeneradorQRLocal.Crear("HEATSEEK-AB12CD34");
        Assert.AreEqual(21, matriz.GetLength(0));
        Assert.AreEqual(21, matriz.GetLength(1));
        Assert.IsTrue(matriz[0, 0]);
        Assert.IsTrue(matriz[3, 3]);
        Assert.IsFalse(matriz[1, 1]);
    }
}

