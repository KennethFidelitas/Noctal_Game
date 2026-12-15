# Noctal — Mecánicas de juego

Prototipo para **Unity 2022.3.62f3**, basado en «Mecánicas de Juego» del GDD del equipo (páginas 3–4), con los patrones de enemigos de las páginas 6–8.

## Ejecutar

1. Abrir esta carpeta desde Unity Hub con Unity 2022.3.62f3.
2. Abrir `Assets/Scenes/MainMenu.unity` y presionar **Play**. La compilación arranca en esta escena.
3. En **Game**, pulsar una tecla o hacer clic para pasar del título al menú. Usar flechas o W/S, Enter, mando o ratón. En Opciones, ajustar con izquierda/derecha o pulsar la mitad correspondiente del botón. Esc vuelve atrás.

**Nueva partida** abre `V2_Entry`. El guardado local registra la sala actual y el desbloqueo del ánima. **Continuar** y **Reintentar** colocan a Tlamani al inicio de la sala con vida y energía recuperadas. El menú de pausa se abre con Esc o Start. La resolución se aplica en el juego compilado. Unity controla el tamaño de Game en el editor.

| Acción | Control |
| --- | --- |
| Caminar | A / D o flechas |
| Saltar | Espacio; soltar antes reduce la altura |
| Ataque corto, también en el aire | J o clic izquierdo |
| Rayo de luz | Mantener K o clic derecho |
| Transformación en puma | Q, después de recoger el ánima |
| Reintentar desde la sala alcanzada | R |
| Pausar / continuar | Esc |

El recorrido conecta Entrada del Templo, Galería de la Luz, Sala de Enemigos, Santuario Corrompido y Cámara de Tenebris. En el santuario se recoge el ánima, se cruza el paso bajo como puma y se usa la luz sobre la sombra y el sello que abre la puerta. Llanthu requiere luz para recibir daño; al derrotarlo hay que iluminar Tenebris para completar el nivel. Las fuentes de energía de la arena se recargan cada ocho segundos.

La vida y la energía son limitadas. Los cristales y los golpes efectivos recuperan energía; las ofrendas recuperan vida. La luz abre defensas, ralentiza el movimiento y prolonga la preparación y recuperación de los enemigos. El puma camina más rápido, salta más alto y golpea con garras.

Para canalizar luz, Tlamani prepara la espada y la sostiene horizontalmente. El haz sale de la punta con un núcleo luminoso, halo, chispas y destello de contacto. Las piernas conservan la caminata y adoptan una postura aérea al saltar. La preparación dura 0,24 segundos y no consume energía; al soltar el control, el rayo cesa y el arma baja.

## Alcance y recursos

Se reutilizan los sprites de Tlamani y los tiles del proyecto. El puma, los cuatro tipos de enemigo y Llanthu tienen **representaciones gráficas provisionales**, hechas con mallas de colores, que el equipo puede sustituir por su arte final. Las cifras de daño, vida y energía son valores de prototipo, ya que el GDD no los especifica. La música, los efectos y la interfaz se cargan en tiempo de ejecución.

`Entrada_Pasillo` e `Intro` conservan el trabajo anterior de movimiento y dash. El recorrido nuevo usa las mecánicas del GDD y es la primera escena de compilación.

## Archivos y documentación

- `Assets/Scripts/Tlamani/TlamaniMotor.cs`: movimiento, salto y físicas.
- `TlamaniAbilities.cs`: ataque, transformación y luz; `TlamaniVitals.cs`: salud.
- `TlamaniLightFx.cs` y `Assets/Mechanics/SolarLight.shader`: brillo, filamentos, chispas y contacto del rayo.
- `NoctalEnemy.cs` y `NoctalProjectile.cs`: patrones y ataques de enemigos.
- `NoctalLightTarget.cs` y `NoctalPickup.cs`: mecanismos y recursos.
- `NoctalLevel.cs` y `NoctalHud.cs`: avance, reintento, pausa, victoria e interfaz.
- `Assets/Prefabs/Tlamani_Mecanicas.prefab`: personaje del recorrido GDD.
- [Documentación de mecánicas](docs/mecanicas-gdd.md).
- [Documento Word con texto y capturas](docs/Tlamani_Documentacion.docx).
- [Informe de pruebas PlayMode](docs/test-results-gdd.xml).
- [Documentación anterior de movimiento y dash](docs/movimiento-tlamani.md).

## Verificación

En Unity: **Window > General > Test Runner > PlayMode > Run All**. Los tests usan Physics2D real y cubren las habilidades, los patrones enemigos, las interacciones del recorrido y las regresiones del movimiento. También comprueban la preparación de la espada, la salida de luz, las paredes cercanas y la limpieza de efectos al interrumpir la habilidad. Los casos de integración suspenden la IA para aislar las interacciones; otros casos verifican los patrones con IA activa. Las capturas de `docs/capturas/07` a `17` proceden de la cámara de Unity durante PlayMode.

La escena está guardada y lista para jugar. **Noctal > Abrir mecanicas del GDD** la abre. La herramienta **Noctal > Construir recorrido de mecanicas GDD** regenera la escena y los assets de demostración; usarla solo si se desea reemplazar esa configuración generada.
