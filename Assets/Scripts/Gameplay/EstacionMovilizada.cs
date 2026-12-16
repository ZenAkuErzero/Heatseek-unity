using UnityEngine;

/// <summary>Identidad de dominio y estado común de la estación móvil.</summary>
public class EstacionMovilizada : EstacionBase
{
    [SerializeField] private ConfiguracionMovil configuracion;
    [SerializeField] private Sprite spriteUnidad;
    public bool ModoEscaneoActivo { get; private set; }
    public ConfiguracionMovil Configuracion => configuracion;
    public Sprite Sprite => configuracion != null && configuracion.sprite != null ? configuracion.sprite : spriteUnidad;

    protected virtual void Start()
    {
        if (Sprite != null)
        {
            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
            if (renderer != null) renderer.sprite = Sprite;
        }
    }

    public virtual void ActivarModoEscaneo()
    {
        if (EstaActiva) ModoEscaneoActivo = true;
    }

    public virtual void DesactivarModoEscaneo() => ModoEscaneoActivo = false;

    protected void EstablecerEscaneoActivo(bool activo) => ModoEscaneoActivo = activo && EstaActiva;

    public override void DetenerFuncionamiento()
    {
        DesactivarModoEscaneo();
        base.DetenerFuncionamiento();
    }
}
