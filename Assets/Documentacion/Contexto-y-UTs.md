# Heatseek: contexto y guía de las UT

## Contexto del juego

Heatseek es un juego de gestión de un vivero con presentación de defensa por oleadas. El objetivo es mantener sanas las plántulas mientras cambia el clima y proteger la reserva de agua del vivero. La ruta serpenteante representa el corredor de estrés que las estaciones vigilan; las parcelas verdes son suelo donde se pueden instalar dispositivos.

La partida se juega así: se instalan cámaras y estaciones en suelo edificable, se observan los índices de estrés hídrico (EHC), se atienden los focos con microaspersión y se mantienen las cámaras limpias. Al iniciar una oleada aumenta el calor y cae la humedad, con lo que las plantas acumulan estrés. Si el estrés supera el umbral, aparece la alerta y se recomienda usar el visor móvil. Agua, energía y silo son recursos distintos; las compras y el mantenimiento gastan agua y energía, y el silo representa la reserva cuya pérdida puede terminar la partida.

## Qué hace cada UT

1. **Centro de Procesamiento** (`CentroProcesamiento`, `CentroProcesamientoManager`, `CentroProcesamientoConfig`): cuesta agua y energía, ocupa una parcela válida y cada 10 segundos genera 5 créditos hídricos. Se recicla por el 50% exacto del coste inicial.
2. **Estación Movilizada** (`EstacionMovilizadaController`, `EscanerMovil`, `VisorMovilUI`, `ConfiguracionMovil`): el botón activa el visor arrastrable. El escáner lógico localiza plántulas con estrés dentro del radio; marca focos y dispara una ráfaga de precisión si hay recursos.
3. **Cámara Térmica SBC** (`CamaraSBC`, `ConoVision`, `MapaCalorTermico`): se instala en una parcela, vigila plantas en un cono, calcula IEC/EHC, degrada su cobertura por humedad y viento, produce lecturas térmicas y riega automáticamente los casos críticos. Limpiar lente cuesta agua; reciclarla devuelve la mitad del coste.
4. **Condición Atmosférica** (`AtmosphericManager`, `Planta`, `PerfilAtmosfericoData`, `AlertaEstresHUD`, `AudioManager`): temperatura, humedad, radiación y viento cambian el estrés. El follaje transiciona de verde a rojo; al superar el umbral aparece una alerta y suena un tono.
5. **Interfaz de Teléfono Móvil** (`BotonModoMovil`, `VisorMovilUI`, `GeneradorQRLocal`): permite activar el escaneo manual y arrastrar el marco sobre la cuadrícula. El panel de vinculación genera un QR con un código local.
6. **Interfaz Térmica** (`InterfazTermicaUI`, `SensorEHC`, `GraficaTendenciaUI`, `CausasEstresUI`): presenta el valor EHC y severidad, clima, causas y tendencia; registra lecturas y alertas localmente. También ofrece acciones para guardar y sincronizar.
7. **Reciclaje** (`EstacionBase`, `GridManager`, `ResourceManager`, controladores de estación): solo se habilita al seleccionar una parcela ocupada; detiene y retira la estación, libera la parcela y reembolsa exactamente el 50% de su coste inicial.
8. **Interfaz de Estaciones** (`PresentacionTowerDefense`, `ControladorPartidaHeatseek`): ofrece seis acciones: microaspersión, cámara SBC, centro de procesamiento, estación móvil, panel térmico y modo teléfono. Las opciones de instalación se validan contra la cuadrícula y el saldo real.

## Cómo probar manualmente en Unity

1. Abre `Assets/Scenes/SampleScene.unity` y entra en **Play**.
2. Elige una de las cuatro tarjetas de instalación/aspersión y pulsa una parcela. Las rutas no aceptan instalaciones; una parcela ocupada tampoco.
3. Coloca un Centro de Procesamiento y espera 10 segundos para ver aumentar el agua.
4. Coloca una cámara y abre el panel térmico. Limpia el lente desde una cámara seleccionada; prueba reciclarla y verifica el reembolso.
5. Coloca una Estación Móvil, activa el modo teléfono y arrastra su visor sobre las plantas; las ráfagas consumen recursos y reducen su estrés.
6. Pulsa **Iniciar oleada** para elevar el estrés ambiental y comprobar el cambio de follaje y las alertas.

## Alcance de servicios externos

El registro se guarda en un archivo JSON dentro de `Application.persistentDataPath`, por lo que las lecturas sobreviven al cierre y funcionan sin conexión. La sincronización necesita configurar un endpoint HTTP real. El QR contiene un token de vinculación local; no hay un servidor de emparejamiento, notificaciones push ni una aplicación móvil asociada en este proyecto todavía. El visor funciona como herramienta de juego en pantalla, no como acceso al hardware de cámara de un teléfono.
