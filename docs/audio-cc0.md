# Audio de Noctal

## Dedicación al dominio público

Los cinco temas, sus composiciones y los 27 efectos de `Assets/Resources/NoctalAudio` se ofrecen bajo [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/deed.es). En la medida permitida por la ley, se renuncia a los derechos de autor y derechos afines sobre estos audios. Se permite copiar, modificar y distribuir el audio, incluso comercialmente, sin atribución obligatoria. [Texto legal](https://creativecommons.org/publicdomain/zero/1.0/legalcode).

La dedicación abarca exclusivamente estos audios. El código, el arte, las marcas y los demás recursos del juego quedan fuera de su alcance.

## Origen y reproducción

Las melodías, patrones de percusión y timbres se generan en [Tools/noctal_audio.py](../Tools/noctal_audio.py) a partir de osciladores, ruido filtrado y reverberación sintética. No se usaron grabaciones, samples, pistas ni bancos de sonidos de terceros. Las versiones utilizadas fueron Python 3.12, NumPy 2.5.5, SciPy 1.18.1 y SoundFile 0.14.0. Ejecutar `python Tools/noctal_audio.py` desde la raíz sobrescribe los 32 audios. Unity puede reproducir los archivos ya generados sin instalar Python.

| Música OGG estéreo | BPM | Uso |
|---|---:|---|
| Moon | 72 | Menú, introducción y pantalla de derrota |
| Temple | 84 | Pasillo y entrada |
| Light | 80 | Galería, santuario y cámara tras vencer a Llanthu |
| Hunt | 112 | Sala de enemigos |
| Eclipse | 132 | Llanthu y Xolopitemac |

| Efectos WAV mono | Eventos |
|---|---|
| Step, Land, Jump, Dash | Desplazamiento, aterrizaje, salto normal o de pared e impulso |
| Blade, Claw, Morph | Espada, garra y transformación |
| Charge, Beam | Preparación y canalización continua de la luz |
| Hit, Guard, Fallen, Hurt, Death | Golpe, bloqueo, enemigo abatido, daño y muerte del personaje |
| Warning, Lunge, Shot, Quake, Weak | Aviso, ataque, disparo, impacto del jefe y vulnerabilidad |
| Energy, Health, Anima, Mist, Unseal | Recursos, disipación de sombras y apertura del sello |
| Select, Pause, Victory | Selección y reintento, pausa y victoria |

## Prueba en Unity

El controlador [NoctalAudio](../Assets/Scripts/Tlamani/NoctalAudio.cs) se inicia automáticamente y persiste al cambiar de escena. Los niveles generales están en MusicVolume y EffectsVolume. El bucle Beam tiene volumen independiente en LateUpdate.

1. Abrir Mecanicas_Noctal y caminar, saltar y atacar. Comprobar el cambio de música al entrar en cada sala y al retroceder.
2. Mantener K y soltarlo. Repetir con pausa, muerte y reintento. El zumbido debe cesar en cada caso.
3. En Final_Boss, escuchar la señal antes del salto, el impacto, los disparos y la ventana de vulnerabilidad. Al ganar debe oírse Victory aunque el tiempo del juego esté detenido.
4. Pasar de MainMenu a Intro y comprobar que Moon continúa sin duplicarse.
