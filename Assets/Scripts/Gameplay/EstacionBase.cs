using UnityEngine;
using ProyectoHeatseek.Core;

public class EstacionBase : MonoBehaviour
{
    [Header("Datos Base de Estación")]
    [SerializeField] protected string nombreEstacion = "Estación";
    [SerializeField] protected float costoInicial = 100f;
    [SerializeField] protected float costoEnergiaInicial = 0f;

    protected GameObject casillaAsociada;
    protected bool estaActiva = true;
    private readonly ReciclajeManager _reciclajeManager = new ReciclajeManager();

    public string NombreEstacion => nombreEstacion;

    public float CostoInicial
    {
        get => costoInicial;
        set => costoInicial = Mathf.Max(0f, value);
    }

    public float CostoEnergiaInicial
    {
        get => costoEnergiaInicial;
        set => costoEnergiaInicial = Mathf.Max(0f, value);
    }

    public GameObject CasillaAsociada
    {
        get => casillaAsociada;
        set => casillaAsociada = value;
    }

    public bool EstaActiva => estaActiva;

    public virtual void InicializarEstacion(float costoConstruccion, GameObject casilla = null, float costoEnergia = 0f)
    {
        CostoInicial = costoConstruccion;
        CostoEnergiaInicial = costoEnergia;
        casillaAsociada = casilla;
        estaActiva = true;
    }

    public virtual float CalcularReembolso()
    {
        return _reciclajeManager.CalcularReembolso(costoInicial);
    }

    public virtual (float agua, float energia) CalcularReembolsoCompleto()
    {
        return _reciclajeManager.CalcularReembolsoDual(costoInicial, costoEnergiaInicial);
    }

    public virtual void DetenerFuncionamiento()
    {
        estaActiva = false;
    }

    public virtual void AlColocarEnCasilla(Casilla casilla)
    {
        if (casilla == null) return;
        casillaAsociada = casilla.gameObject;
        estaActiva = true;
    }
}
