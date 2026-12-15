using System;
using UnityEngine;

public class GestorDeRecursos : MonoBehaviour
{
    [SerializeField] private int creditosAgua = 120;
    [SerializeField] private int creditosEnergia = 75;

    public int CreditosAgua => creditosAgua;
    public int CreditosEnergia => creditosEnergia;

    public event Action<int, int> OnRecursosCambiados;

    public bool TieneRecursosSuficientes(int costoAgua, int costoEnergia)
    {
        return creditosAgua >= costoAgua && creditosEnergia >= costoEnergia;
    }

    public bool IntentarDescontarCreditos(int costoAgua, int costoEnergia)
    {
        if (!TieneRecursosSuficientes(costoAgua, costoEnergia))
            return false;

        creditosAgua -= costoAgua;
        creditosEnergia -= costoEnergia;
        OnRecursosCambiados?.Invoke(creditosAgua, creditosEnergia);
        return true;
    }

    public void ReembolsarReciclaje(EstructuraData estructura)
    {
        if (estructura == null) return;

        creditosAgua += estructura.ReembolsoAgua;
        creditosEnergia += estructura.ReembolsoEnergia;
        OnRecursosCambiados?.Invoke(creditosAgua, creditosEnergia);
    }
}