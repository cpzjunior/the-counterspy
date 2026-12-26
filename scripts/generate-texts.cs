#:property PublishAot=false
// Generates src/TheCounterspy/Content/Lang/{en,pt-BR,es,it,de}.json from the table below.
// Every text lives in one place with all five languages side by side, so a key can never be
// added to one language and forgotten in another. Run from the repository root:
//
//     dotnet run scripts/generate-texts.cs
//
// Rules (checked by the tests): Latin-1 characters only (the fonts have nothing else), and
// placeholders {0}, {1}... must match across languages.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

var codes = new[] { "en", "pt-BR", "es", "it", "de" };

// Key, English, Portuguese (Brazil), Spanish, Italian, German.
var texts = new (string Key, string En, string Pt, string Es, string It, string De)[]
{
    // Language screen, options, capture and pause.
    ("language.choose", "Choose your language", "Escolha seu idioma", "Elige tu idioma", "Scegli la tua lingua", "Wähle deine Sprache"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("quit.confirm", "Quit the game?", "Sair do jogo?", "¿Salir del juego?", "Uscire dal gioco?", "Spiel beenden?"),
    ("quit.yes", "Yes, quit", "Sim, sair", "Sí, salir", "Sì, esci", "Ja, beenden"),
    ("quit.no", "Cancel", "Cancelar", "Cancelar", "Annulla", "Abbrechen"),
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),
    ("menu.hint.touch", "Tap: select  ·  Tap again or OK: confirm", "Toque: selecionar  ·  Toque de novo ou OK: confirmar", "Toque: seleccionar  ·  Otro toque u OK: confirmar", "Tocco: seleziona  ·  Altro tocco o OK: conferma", "Tippen: auswählen  ·  Nochmal oder OK: bestätigen"),
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.display", "Display", "Tela", "Pantalla", "Schermo", "Anzeige"),
    ("options.theme", "Theme", "Tema", "Tema", "Tema", "Farbschema"),
    ("options.visualEffects", "Motion effects", "Efeitos de movimento", "Efectos de movimiento", "Effetti di movimento", "Bewegungseffekte"),
    ("options.visualEffects.help", "Screen shake and particles. Turn them off if motion bothers you.", "Tremor de tela e partículas. Desligue se o movimento incomodar.", "Temblor de pantalla y partículas. Desactívalos si el movimiento te molesta.", "Tremolio dello schermo e particelle. Disattivali se il movimento ti disturba.", "Bildschirmwackeln und Partikel. Schalte sie aus, wenn Bewegung dich stört."),
    ("options.on", "On", "Ligado", "Sí", "Sì", "An"),
    ("options.off", "Off", "Desligado", "No", "No", "Aus"),
    ("options.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("display.windowed", "Window", "Janela", "Ventana", "Finestra", "Fenster"),
    ("display.fullscreen", "Fullscreen", "Tela cheia", "Pantalla completa", "Schermo intero", "Vollbild"),
    ("theme.RetroGreen", "Retro green", "Verde retrô", "Verde retro", "Verde retrò", "Retro-Grün"),
    ("theme.Sunset", "Sunset", "Pôr do sol", "Atardecer", "Tramonto", "Sonnenuntergang"),
    ("theme.Paper", "Paper", "Papel", "Papel", "Carta", "Papier"),
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("saves.temporary", "Saves are in a temporary folder and may be lost", "Os saves estão em uma pasta temporária e podem se perder", "Las partidas están en una carpeta temporal y pueden perderse", "I salvataggi sono in una cartella temporanea e possono andare persi", "Spielstände liegen in einem temporären Ordner und können verloren gehen"),
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),

    // Main menu.
    ("menu.subtitle", "Infiltrate. Disguise. Discover.", "Infiltre. Disfarce. Descubra.", "Infíltrate. Disfrázate. Descubre.", "Infiltrati. Travestiti. Scopri.", "Einschleusen. Verkleiden. Enttarnen."),
    ("menu.campaign", "Campaign", "Campanha", "Campaña", "Campagna", "Kampagne"),
    ("menu.quickMission", "Quick mission", "Missão rápida", "Misión rápida", "Missione veloce", "Schnelle Mission"),
    ("theme.Noir", "Noir", "Noir", "Noir", "Noir", "Noir"),
    ("controls.keyboard", "A/D or arrows: walk  ·  Shift: run  ·  W/S: stairs, elevator  ·  E: use  ·  R: noise  ·  Esc: pause", "A/D ou setas: andar  ·  Shift: correr  ·  W/S: escada, elevador  ·  E: usar  ·  R: barulho  ·  Esc: pausa", "A/D o flechas: andar  ·  Shift: correr  ·  W/S: escalera, ascensor  ·  E: usar  ·  R: ruido  ·  Esc: pausa", "A/D o frecce: cammina  ·  Shift: corri  ·  W/S: scale, ascensore  ·  E: usa  ·  R: rumore  ·  Esc: pausa", "A/D oder Pfeile: gehen  ·  Shift: rennen  ·  W/S: Treppe, Aufzug  ·  E: benutzen  ·  R: Lärm  ·  Esc: Pause"),
    ("controls.gamepad", "Gamepad  -  Stick: walk, stairs  ·  RB: run  ·  A: use  ·  B: noise  ·  Start: pause", "Controle  -  Analógico: andar, escada  ·  RB: correr  ·  A: usar  ·  B: barulho  ·  Start: pausa", "Mando  -  Stick: andar, escalera  ·  RB: correr  ·  A: usar  ·  B: ruido  ·  Start: pausa", "Gamepad  -  Levetta: cammina, scale  ·  RB: corri  ·  A: usa  ·  B: rumore  ·  Start: pausa", "Gamepad  -  Stick: gehen, Treppe  ·  RB: rennen  ·  A: benutzen  ·  B: Lärm  ·  Start: Pause"),
    ("controls.touch", "Left thumb: walk, stairs  ·  Right side: tap to use, hold to run  ·  Button on the bar: noise", "Polegar esquerdo: andar, escada  ·  Lado direito: toque para usar, segure para correr  ·  Botão na barra: barulho", "Pulgar izquierdo: andar, escalera  ·  Lado derecho: toca para usar, mantén para correr  ·  Botón de la barra: ruido", "Pollice sinistro: cammina, scale  ·  Lato destro: tocca per usare, tieni per correre  ·  Pulsante sulla barra: rumore", "Linker Daumen: gehen, Treppe  ·  Rechte Seite: tippen zum Benutzen, halten zum Rennen  ·  Knopf auf der Leiste: Lärm"),
    ("debug.hint", "F9: complete  ·  F10: get captured", "F9: concluir  ·  F10: ser capturado", "F9: completar  ·  F10: ser capturado", "F9: completa  ·  F10: farsi catturare", "F9: abschließen  ·  F10: gefasst werden"),
    ("pause.quit", "Abandon mission", "Abandonar missão", "Abandonar misión", "Abbandona la missione", "Mission abbrechen"),

    // Campaign.
    ("campaign.title", "Contracts", "Contratos", "Contratos", "Contratti", "Aufträge"),
    ("campaign.needs", "Needs {0} stars", "Exige {0} estrelas", "Pide {0} estrellas", "Servono {0} stelle", "Braucht {0} Sterne"),
    ("campaign.needs.one", "Needs {0} star", "Exige {0} estrela", "Pide {0} estrella", "Serve {0} stella", "Braucht {0} Stern"),
    ("campaign.reset", "Reset campaign progress", "Apagar progresso", "Borrar progreso", "Azzera i progressi", "Fortschritt zurücksetzen"),
    ("campaign.resetConfirm", "Press again to erase", "Pressione de novo para apagar", "Pulsa otra vez para borrar", "Premi di nuovo per cancellare", "Nochmal drücken zum Löschen"),
    ("campaign.reset.help", "Erases every star and record.", "Apaga todas as estrelas e recordes.", "Borra todas las estrellas y récords.", "Cancella tutte le stelle e i record.", "Löscht alle Sterne und Rekorde."),
    ("campaign.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("campaign.help", "Each contract gives up to three stars: fulfill it, leave no trace, and beat the par time. Stars bring new clients.", "Cada contrato dá até três estrelas: cumprir, não deixar rastro e bater o tempo-alvo. Estrelas trazem novos clientes.", "Cada contrato da hasta tres estrellas: cumplirlo, no dejar rastro y batir el tiempo objetivo. Las estrellas traen nuevos clientes.", "Ogni contratto dà fino a tre stelle: portarlo a termine, non lasciare tracce e battere il tempo. Le stelle portano nuovi clienti.", "Jeder Auftrag gibt bis zu drei Sterne: erfüllen, keine Spuren hinterlassen, Zielzeit schlagen. Sterne bringen neue Kunden."),
    ("campaign.locked.help", "Collect {0} stars to be offered this contract.", "Junte {0} estrelas para receber este contrato.", "Reúne {0} estrellas para recibir este contrato.", "Raccogli {0} stelle per ricevere questo contratto.", "Sammle {0} Sterne, um diesen Auftrag zu bekommen."),
    ("campaign.locked.help.one", "Collect {0} star to be offered this contract.", "Junte {0} estrela para receber este contrato.", "Consigue {0} estrella para recibir este contrato.", "Ottieni {0} stella per ricevere questo contratto.", "Sammle {0} Stern, um diesen Auftrag zu bekommen."),
    ("campaign.case", "Papers: {0}  ·  Guards: {1}", "Papéis: {0}  ·  Guardas: {1}", "Papeles: {0}  ·  Guardias: {1}", "Documenti: {0}  ·  Guardie: {1}", "Papiere: {0}  ·  Wächter: {1}"),
    ("campaign.par", "Par time: {0}", "Tempo-alvo: {0}", "Tiempo objetivo: {0}", "Tempo da battere: {0}", "Zielzeit: {0}"),
    ("campaign.bestTime", "Best time: {0}", "Melhor tempo: {0}", "Mejor tiempo: {0}", "Miglior tempo: {0}", "Bestzeit: {0}"),

    // Contracts: name, description (campaign screen), help and story (briefing), epilogue.
    ("contract.Startup", "The Startup", "A Startup", "La Startup", "La Startup", "Das Start-up"),
    ("contract.Agency", "The Agency", "A Agência", "La Agencia", "L'Agenzia", "Die Agentur"),
    ("contract.Bank", "The Bank", "O Banco", "El Banco", "La Banca", "Die Bank"),
    ("contract.Laboratory", "The Laboratory", "O Laboratório", "El Laboratorio", "Il Laboratorio", "Das Labor"),
    ("contract.Tower", "The Tower", "A Torre", "La Torre", "La Torre", "Der Turm"),
    ("contract.Headquarters", "Headquarters", "O Quartel-General", "El Cuartel General", "Quartier Generale", "Das Hauptquartier"),
    ("contract.Startup.description", "Someone is selling the app before it exists. One sleepy guard and two papers.", "Alguém está vendendo o aplicativo antes de ele existir. Um guarda sonolento e dois papéis.", "Alguien vende la aplicación antes de que exista. Un guardia dormilón y dos papeles.", "Qualcuno vende l'app prima ancora che esista. Una guardia assonnata e due documenti.", "Jemand verkauft die App, bevor es sie gibt. Ein schläfriger Wächter und zwei Papiere."),
    ("contract.Agency.description", "The slogans leak a day early, and the proof is on paper. Steal it before anybody notices you.", "Os slogans vazam um dia antes, e a prova está no papel. Pegue tudo antes que percebam você.", "Los eslóganes se filtran un día antes y la prueba está en papel. Róbala antes de que te vean.", "Gli slogan escono un giorno prima e la prova è su carta. Rubala prima che ti notino.", "Die Slogans sickern zu früh durch, und der Beweis liegt auf Papier. Stiehl ihn, bevor dich jemand bemerkt."),
    ("contract.Bank.description", "Vault plans are for sale, and one of the papers is in the vault itself.", "A planta do cofre está à venda, e um dos papéis está dentro da própria área do cofre.", "Los planos de la caja fuerte están en venta, y uno de los papeles está en la propia cámara.", "Le piante del caveau sono in vendita, e uno dei documenti è proprio nel caveau.", "Tresorpläne stehen zum Verkauf, und eines der Papiere liegt im Tresorbereich selbst."),
    ("contract.Laboratory.description", "A formula walks out the door every week. The cameras never blink.", "Uma fórmula sai pela porta toda semana. As câmeras nunca piscam.", "Cada semana sale una fórmula por la puerta. Las cámaras nunca parpadean.", "Ogni settimana una formula esce dalla porta. Le telecamere non battono ciglio.", "Jede Woche spaziert eine Formel hinaus. Die Kameras blinzeln nie."),
    ("contract.Tower.description", "The spy knows you are coming and locked the evidence away. Two of the papers are in safes.", "O espião sabe que você vem e trancou as provas. Dois dos papéis estão em cofres.", "El espía sabe que vienes y guardó las pruebas bajo llave. Dos de los papeles están en cajas fuertes.", "La spia sa che stai arrivando e ha messo le prove sotto chiave. Due documenti sono in cassaforte.", "Der Spion weiß, dass du kommst, und hat die Beweise weggeschlossen. Zwei Papiere liegen in Safes."),
    ("contract.Headquarters.description", "The people behind it all. Lights out, veteran guards, and a spy who will come for you.", "Quem está por trás de tudo. Luzes apagadas, guardas veteranos e um espião que virá atrás de você.", "Quienes están detrás de todo. Luces apagadas, guardias veteranos y un espía que irá a por ti.", "Chi sta dietro a tutto. Luci spente, guardie veterane e una spia che verrà a prenderti.", "Die Leute hinter allem. Licht aus, erfahrene Wächter und ein Spion, der dich holen kommt."),
    ("contract.Startup.help", "Search the desks with the yellow sign, out of everybody's sight: two hold a paper. After the last one the alarm goes off. Hide in a locker and wait for the guard to give up. A noise lures him away.", "Vasculhe as mesas com o sinal amarelo, longe dos olhares: duas guardam um papel. Depois do último, o alarme toca. Esconda-se em um armário e espere o guarda desistir. Um barulho o atrai para longe.", "Registra las mesas con la señal amarilla, sin que te vean: dos guardan un papel. Tras el último suena la alarma. Escóndete en una taquilla y espera a que el guardia se rinda. Un ruido lo atrae lejos.", "Perquisisci le scrivanie con il segno giallo, senza farti vedere: due nascondono un documento. Dopo l'ultimo scatta l'allarme. Nasconditi in un armadietto finché la guardia si arrende. Un rumore la attira altrove.", "Durchsuche ungesehen die Tische mit dem gelben Zeichen: Zwei bergen ein Papier. Nach dem letzten geht der Alarm los. Versteck dich im Spind, bis der Wächter aufgibt. Lärm lockt ihn weg."),
    ("contract.Agency.help", "Steal 3 papers. Each one makes the guards sharper, and the last one locks the building down: hide, change clothes, then get out. Employees call security if they see you snooping. Disguises work from afar, not up close. Turn off lights and make noise to open a way.", "Pegue 3 papéis. Cada um deixa os guardas mais atentos, e o último fecha o prédio: suma, troque de roupa e só então saia. Funcionários chamam a segurança se virem você mexendo. Disfarces só enganam de longe. Use as luzes e o barulho.", "Roba 3 papeles. Cada uno alerta más a los guardias, y el último cierra el edificio: escóndete, cámbiate y luego sal. Los empleados llaman a seguridad si te ven husmeando. Los disfraces solo engañan de lejos. Usa las luces y el ruido.", "Ruba 3 documenti. Ognuno allerta di più le guardie, e l'ultimo blocca l'edificio: nasconditi, cambiati e poi esci. I dipendenti chiamano la sicurezza se ti vedono frugare. I travestimenti ingannano solo da lontano. Usa luci e rumore.", "Stiehl 3 Papiere. Jedes macht die Wächter wachsamer, das letzte riegelt das Gebäude ab: verstecken, umziehen, dann raus. Angestellte rufen die Security, wenn du schnüffelst. Verkleidungen täuschen nur von weitem. Nutze Licht und Lärm."),
    ("contract.Bank.help", "One paper is always in the red zone. Hold up or down at the elevator to call it and ride: guards only take the stairs. A uniform opens every zone, but real guards see through it up close.", "Um papel está sempre na zona vermelha. Segure para cima ou para baixo no elevador para chamar e andar: os guardas só usam a escada. O uniforme abre todas as zonas, mas de perto não engana um guarda.", "Un papel está siempre en la zona roja. Mantén arriba o abajo en el ascensor para llamarlo y viajar: los guardias solo usan la escalera. El uniforme abre todas las zonas, pero de cerca no engaña.", "Un documento è sempre nella zona rossa. Tieni premuto su o giù all'ascensore per chiamarlo e salire: le guardie usano solo le scale. L'uniforme apre ogni zona, ma da vicino non inganna.", "Ein Papier liegt immer in der roten Zone. Halte am Aufzug hoch oder runter zum Rufen und Fahren: Wächter nehmen nur die Treppe. Die Uniform öffnet alle Zonen, täuscht aber aus der Nähe nicht."),
    ("contract.Laboratory.help", "Cameras judge you like a guard would, but they are blind in the dark: turn off the light of the room first. Somebody will come to turn it back on, so be quick. The lab coat opens the blue zones.", "As câmeras julgam você como um guarda, mas são cegas no escuro: apague antes a luz da sala. Alguém virá acender, então seja rápido. O jaleco abre as zonas azuis.", "Las cámaras te juzgan como un guardia, pero a oscuras no ven: apaga antes la luz de la sala. Alguien vendrá a encenderla, así que date prisa. La bata abre las zonas azules.", "Le telecamere ti giudicano come una guardia, ma al buio sono cieche: spegni prima la luce della stanza. Qualcuno verrà a riaccenderla, quindi fai in fretta. Il camice apre le zone blu.", "Kameras urteilen wie ein Wächter, sind aber im Dunkeln blind: Mach zuerst das Licht im Raum aus. Jemand kommt es wieder anschalten, also beeil dich. Der Kittel öffnet die blauen Zonen."),
    ("contract.Tower.help", "A safe takes 5 seconds and clicks loudly: guards on the floor come to look. It remembers how far you got, so stop, hide and come back. Lure the guards away before you start.", "Um cofre leva 5 segundos e faz cliques altos: os guardas do andar vêm olhar. Ele guarda o progresso, então pare, esconda-se e volte. Atraia os guardas para longe antes de começar.", "Una caja fuerte tarda 5 segundos y hace clics fuertes: los guardias de la planta vienen a mirar. Conserva el progreso: para, escóndete y vuelve. Aleja a los guardias antes de empezar.", "Una cassaforte richiede 5 secondi e scatta rumorosamente: le guardie del piano vengono a vedere. Ricorda i progressi: fermati, nasconditi e torna. Attira le guardie altrove prima di iniziare.", "Ein Safe braucht 5 Sekunden und klickt laut: Wächter der Etage sehen nach. Er merkt sich den Fortschritt, also hör auf, versteck dich und komm wieder. Lock die Wächter vorher weg."),
    ("contract.Headquarters.help", "You only see what the light reaches. After the last paper the spy hunts you: faster than the guards, takes the elevator, and is not fooled by clothes. Doors, lockers and noise still work.", "Você só vê o que a luz alcança. Depois do último papel, o espião caça você: é mais rápido que os guardas, usa o elevador e não cai em disfarces. Portas, armários e barulho ainda funcionam.", "Solo ves lo que alcanza la luz. Tras el último papel, el espía te da caza: es más rápido que los guardias, usa el ascensor y no cae en disfraces. Puertas, taquillas y ruido aún funcionan.", "Vedi solo dove arriva la luce. Dopo l'ultimo documento la spia ti dà la caccia: è più veloce delle guardie, usa l'ascensore e non cade nei travestimenti. Porte, armadietti e rumori funzionano ancora.", "Du siehst nur, was das Licht erreicht. Nach dem letzten Papier jagt dich der Spion: schneller als die Wächter, nimmt den Aufzug, fällt auf keine Verkleidung herein. Türen, Spinde und Lärm helfen weiter."),
    ("briefing.Startup", "\"Our competitor launched our idea. Twice.\" The founder looks very young and very tired. \"Somebody here is talking, and there are papers to prove it. Walk in as a visitor, take them, and walk out again.\"", "\"O concorrente lançou a nossa ideia. Duas vezes.\" O fundador parece muito jovem e muito cansado. \"Alguém aqui está falando demais, e há papéis que provam isso. Entre como visitante, pegue tudo e saia.\"", "\"La competencia lanzó nuestra idea. Dos veces.\" El fundador parece muy joven y muy cansado. \"Alguien aquí habla demasiado, y hay papeles que lo prueban. Entra como visitante, tómalos y vuelve a salir.\"", "\"La concorrenza ha lanciato la nostra idea. Due volte.\" Il fondatore sembra molto giovane e molto stanco. \"Qualcuno qui parla troppo, e ci sono documenti che lo provano. Entra come visitatore, prendili ed esci.\"", "\"Die Konkurrenz hat unsere Idee herausgebracht. Zweimal.\" Der Gründer wirkt sehr jung und sehr müde. \"Hier redet jemand, und es gibt Papiere, die es beweisen. Geh als Besucher hinein, nimm sie und geh wieder.\""),
    ("briefing.Agency", "An advertising agency hears its own slogans on a rival's radio spot. \"One of us is selling them, and the proof is somewhere in the building. Bring me the papers. If security catches you, we never spoke.\"", "Uma agência de publicidade ouve os próprios slogans no comercial de um rival. \"Um de nós está vendendo tudo, e a prova está em algum lugar do prédio. Traga os papéis. Se a segurança pegar você, nunca conversamos.\"", "Una agencia de publicidad oye sus eslóganes en el anuncio de un rival. \"Uno de nosotros los vende, y la prueba está en algún lugar del edificio. Tráeme los papeles. Si seguridad te atrapa, nunca hablamos.\"", "Un'agenzia pubblicitaria sente i propri slogan nello spot di un rivale. \"Uno di noi li vende, e la prova è da qualche parte nell'edificio. Portami i documenti. Se la sicurezza ti prende, non ci siamo mai parlati.\"", "Eine Werbeagentur hört ihre eigenen Slogans im Spot der Konkurrenz. \"Einer von uns verkauft sie, und der Beweis liegt irgendwo im Gebäude. Bring mir die Papiere. Wenn dich die Security erwischt, haben wir nie gesprochen.\""),
    ("briefing.Bank", "The bank found a drawing of its vault in an online auction. Starting price: rather low. The director is more offended by the price than by the drawing.", "O banco encontrou um desenho do próprio cofre em um leilão na internet. Lance inicial: bem baixo. O diretor está mais ofendido com o preço do que com o desenho.", "El banco encontró un dibujo de su caja fuerte en una subasta en línea. Precio inicial: bastante bajo. Al director le ofende más el precio que el dibujo.", "La banca ha trovato un disegno del suo caveau in un'asta online. Prezzo di partenza: piuttosto basso. Il direttore è più offeso dal prezzo che dal disegno.", "Die Bank fand eine Zeichnung ihres Tresors in einer Online-Auktion. Startpreis: ziemlich niedrig. Den Direktor kränkt der Preis mehr als die Zeichnung."),
    ("briefing.Laboratory", "Three buyers already own the \"unique\" formula of this laboratory. The head of research installed cameras everywhere and is now afraid of them. \"Please look like you belong here.\"", "Três compradores já têm a fórmula \"única\" deste laboratório. A chefe de pesquisa instalou câmeras por toda parte e agora tem medo delas. \"Por favor, pareça alguém daqui.\"", "Tres compradores ya tienen la fórmula \"única\" de este laboratorio. La jefa de investigación instaló cámaras por todas partes y ahora les tiene miedo. \"Por favor, parece alguien de aquí.\"", "Tre acquirenti possiedono già la formula \"unica\" di questo laboratorio. La capo ricerca ha installato telecamere ovunque e ora ne ha paura. \"Per favore, sembra uno di noi.\"", "Drei Käufer besitzen schon die \"einzigartige\" Formel dieses Labors. Die Forschungsleiterin hat überall Kameras aufgehängt und fürchtet sich jetzt vor ihnen. \"Bitte sieh aus, als gehörtest du hierher.\""),
    ("briefing.Tower", "Four contracts, four spies, and all of them paid from the same tower. Somebody there has read your file and locked the evidence in safes. Good ones. They click so loudly that the whole floor can count along.", "Quatro contratos, quatro espiões, todos pagos pela mesma torre. Alguém lá leu a sua ficha e trancou as provas em cofres. Dos bons. Os cliques são tão altos que o andar inteiro consegue contar junto.", "Cuatro contratos, cuatro espías, y a todos les pagaba la misma torre. Alguien allí leyó tu ficha y guardó las pruebas en cajas fuertes. De las buenas. Los clics se oyen en toda la planta.", "Quattro contratti, quattro spie, tutte pagate dalla stessa torre. Qualcuno lì ha letto il tuo fascicolo e ha chiuso le prove in cassaforte. Di quelle buone. Gli scatti si sentono in tutto il piano.", "Vier Aufträge, vier Spione, alle bezahlt aus demselben Turm. Jemand dort hat deine Akte gelesen und die Beweise in Safes gesperrt. Gute Safes. Sie klicken so laut, dass die ganze Etage mitzählen kann."),
    ("briefing.Headquarters", "No client this time. The trail ends at a building with no name and no lights. Whoever recruits the spies works here, pretending to be staff. End it tonight.", "Desta vez não há cliente. A trilha termina em um prédio sem nome e sem luz. Quem recruta os espiões trabalha aqui, fingindo ser funcionário. Acabe com isso hoje.", "Esta vez no hay cliente. El rastro termina en un edificio sin nombre y sin luces. Quien recluta a los espías trabaja aquí, fingiendo ser empleado. Termínalo esta noche.", "Stavolta non c'è cliente. La pista finisce in un edificio senza nome e senza luci. Chi recluta le spie lavora qui, fingendosi un dipendente. Chiudila stanotte.", "Diesmal gibt es keinen Kunden. Die Spur endet an einem Gebäude ohne Namen und ohne Licht. Wer die Spione anwirbt, arbeitet hier, getarnt als Angestellter. Beende es heute Nacht."),
    ("epilogue.Startup", "The founder reads the name, {0}, and sits down. Then he offers to pay you in shares. You ask for money.", "O fundador lê o nome, {0}, e se senta. Depois oferece pagar com ações. Você pede dinheiro.", "El fundador lee el nombre, {0}, y se sienta. Luego ofrece pagarte en acciones. Tú pides dinero.", "Il fondatore legge il nome, {0}, e si siede. Poi propone di pagarti in azioni. Tu chiedi denaro.", "Der Gründer liest den Namen, {0}, und setzt sich. Dann bietet er dir Anteile an. Du bittest um Geld."),
    ("epilogue.Agency", "You put the papers on the client's desk. The client reads the name twice: \"{0}. We had lunch together yesterday.\"", "Você põe os papéis na mesa do contratante. Ele lê o nome duas vezes: \"{0}. Almoçamos juntos ontem.\"", "Pones los papeles en la mesa del cliente. Lee el nombre dos veces: \"{0}. Ayer comimos juntos.\"", "Metti i documenti sulla scrivania del cliente. Legge il nome due volte: \"{0}. Ieri abbiamo pranzato insieme.\"", "Du legst dem Kunden die Papiere auf den Tisch. Er liest den Namen zweimal: \"{0}. Gestern waren wir zusammen essen.\""),
    ("epilogue.Bank", "\"{0}?\" The director shakes his head. \"And for that price!\" The vault gets a new lock.", "\"{0}?\" O diretor balança a cabeça. \"E por aquele preço!\" O cofre ganha uma fechadura nova.", "\"¿{0}?\" El director niega con la cabeza. \"¡Y por ese precio!\" La caja fuerte recibe una cerradura nueva.", "\"{0}?\" Il direttore scuote la testa. \"E a quel prezzo!\" Il caveau riceve una serratura nuova.", "\"{0}?\" Der Direktor schüttelt den Kopf. \"Und zu dem Preis!\" Der Tresor bekommt ein neues Schloss."),
    ("epilogue.Laboratory", "{0} had asked for more cameras every month. The head of research takes them all down and finally sleeps.", "{0} pedia mais câmeras todo mês. A chefe de pesquisa manda tirar todas e enfim consegue dormir.", "{0} pedía más cámaras cada mes. La jefa de investigación las quita todas y por fin duerme.", "{0} chiedeva più telecamere ogni mese. La capo ricerca le fa togliere tutte e finalmente dorme.", "{0} wollte jeden Monat mehr Kameras. Die Forschungsleiterin lässt alle abhängen und schläft endlich."),
    ("epilogue.Tower", "Behind {0}'s name there is an address, and the address has no name. You know where to go next.", "Atrás do nome de {0} há um endereço, e o endereço não tem nome. Você já sabe aonde ir.", "Tras el nombre de {0} hay una dirección, y la dirección no tiene nombre. Ya sabes adónde ir.", "Dietro il nome di {0} c'è un indirizzo, e l'indirizzo non ha nome. Sai già dove andare.", "Hinter dem Namen {0} steht eine Adresse, und die Adresse hat keinen Namen. Du weißt, wohin es geht."),
    ("epilogue.Headquarters", "There is no client, so the papers go to the press, with {0} on the front page. For the first time in years, nobody is watching you. Probably.", "Não há contratante, então os papéis vão para a imprensa, com {0} na primeira página. Pela primeira vez em anos, ninguém está observando você. Provavelmente.", "No hay cliente, así que los papeles van a la prensa, con {0} en portada. Por primera vez en años, nadie te vigila. Probablemente.", "Non c'è cliente, quindi i documenti vanno alla stampa, con {0} in prima pagina. Per la prima volta da anni nessuno ti osserva. Probabilmente.", "Es gibt keinen Kunden, also gehen die Papiere an die Presse, mit {0} auf der Titelseite. Zum ersten Mal seit Jahren beobachtet dich niemand. Vermutlich."),
    ("briefing.number", "Contract {0}", "Contrato {0}", "Contrato {0}", "Contratto {0}", "Auftrag {0}"),
    ("briefing.goal", "{0} papers. Par time: {1}. Best result: no alarm before the last paper.", "{0} papéis. Tempo-alvo: {1}. Melhor resultado: nenhum alarme antes do último papel.", "{0} papeles. Tiempo objetivo: {1}. Mejor resultado: ninguna alarma antes del último papel.", "{0} documenti. Tempo da battere: {1}. Risultato migliore: nessun allarme prima dell'ultimo.", "{0} Papiere. Zielzeit: {1}. Bestes Ergebnis: kein Alarm vor dem letzten Papier."),
    ("briefing.start", "Accept the contract", "Aceitar o contrato", "Aceptar el contrato", "Accetta il contratto", "Auftrag annehmen"),
    ("briefing.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    // Building and disguises.
    ("zone.Public", "PUBLIC", "PÚBLICO", "PÚBLICO", "PUBBLICO", "ÖFFENTLICH"),
    ("zone.Office", "OFFICES", "ESCRITÓRIOS", "OFICINAS", "UFFICI", "BÜROS"),
    ("zone.Tech", "TECHNICAL", "TÉCNICO", "TÉCNICO", "TECNICO", "TECHNIK"),
    ("zone.Security", "SECURITY", "SEGURANÇA", "SEGURIDAD", "SICUREZZA", "SECURITY"),
    ("outfit.Visitor", "Visitor", "Visitante", "Visitante", "Visitatore", "Besucher"),
    ("outfit.Cleaner", "Cleaner", "Faxineiro", "Limpiador", "Pulizie", "Putzkraft"),
    ("outfit.Office", "Office clothes", "Roupa social", "Oficinista", "Impiegato", "Bürokleidung"),
    ("outfit.Technician", "Lab coat", "Jaleco", "Bata", "Camice", "Laborkittel"),
    ("outfit.Guard", "Uniform", "Uniforme", "Uniforme", "Uniforme", "Uniform"),
    ("outfit.Visitor.help", "Public areas only.", "Só áreas públicas.", "Solo zonas públicas.", "Solo aree pubbliche.", "Nur öffentliche Bereiche."),
    ("outfit.Cleaner.help", "May enter offices. Searching still looks odd.", "Pode entrar nos escritórios. Vasculhar ainda é estranho.", "Puede entrar en las oficinas. Registrar aún es raro.", "Può entrare negli uffici. Perquisire resta strano.", "Darf in Büros. Suchen fällt trotzdem auf."),
    ("outfit.Office.help", "Offices, and employees notice you less.", "Escritórios, e os funcionários reparam menos.", "Oficinas, y los empleados se fijan menos.", "Uffici, e i dipendenti ti notano meno.", "Büros, und Angestellte bemerken dich weniger."),
    ("outfit.Technician.help", "Opens the technical areas.", "Abre as áreas técnicas.", "Abre las zonas técnicas.", "Apre le aree tecniche.", "Öffnet die Technikbereiche."),
    ("outfit.Guard.help", "Goes anywhere. Keep away from real guards.", "Entra em tudo. Longe dos guardas de verdade.", "Entra en todo. Lejos de los guardias reales.", "Entra ovunque. Lontano dalle vere guardie.", "Darf überall hin. Fern von echten Wächtern."),

    // Mission bar and prompts.
    ("objective.leave", "Get back to the exit", "Volte para a saída", "Vuelve a la salida", "Torna all'uscita", "Zurück zum Ausgang"),
    ("objective.papers", "Steal the papers ({0}/{1})", "Pegue os papéis ({0}/{1})", "Roba los papeles ({0}/{1})", "Ruba i documenti ({0}/{1})", "Papiere stehlen ({0}/{1})"),
    ("objective.vanish", "Get out of sight!", "Suma de vista!", "¡Desaparece!", "Sparisci!", "Verschwinde!"),
    ("objective.watched", "Exit watched: wait or lure", "Saída vigiada: espere ou atraia", "Salida vigilada: espera o atrae", "Uscita sorvegliata: attendi", "Ausgang bewacht: warten, locken"),
    ("objective.hunted", "The spy is after you: hide", "O espião caça você: esconda-se", "El espía te busca: escóndete", "La spia ti cerca: nasconditi", "Der Spion jagt dich: versteck dich"),
    ("hud.par", "par {0}", "alvo {0}", "meta {0}", "limite {0}", "Ziel {0}"),
    ("hud.noise", "{0}: make noise", "{0}: fazer barulho", "{0}: hacer ruido", "{0}: fai rumore", "{0}: Lärm machen"),
    ("hud.noise.touch", "Make noise", "Fazer barulho", "Hacer ruido", "Fai rumore", "Lärm machen"),
    ("hud.suspicion", "Suspicion", "Suspeita", "Sospecha", "Sospetto", "Verdacht"),
    ("hud.alarm", "ALARM: get out of sight", "ALARME: suma de vista", "ALARMA: desaparece", "ALLARME: sparisci", "ALARM: verschwinde"),
    ("hud.wanted", "Wanted {0}", "Procurado {0}", "Buscado {0}", "Ricercato {0}", "Gesucht {0}"),
    ("odd.Trespassing", "You do not belong here", "Você não devia estar aqui", "No deberías estar aquí", "Non dovresti essere qui", "Du gehörst nicht hierher"),
    ("odd.Wanted", "They know this outfit", "Conhecem essa roupa", "Conocen esa ropa", "Conoscono quei vestiti", "Diese Kleidung ist bekannt"),
    ("odd.Tampering", "They see you snooping", "Estão vendo você mexer", "Te ven husmeando", "Ti vedono frugare", "Man sieht dich schnüffeln"),
    ("odd.Running", "Why are you running?", "Por que a correria?", "¿Por qué corres?", "Perché corri?", "Warum rennst du?"),
    ("odd.Impostor", "This guard knows the team", "Este guarda conhece a equipe", "Este guardia conoce al equipo", "Questa guardia conosce tutti", "Er kennt seine Kollegen"),
    ("odd.CloseLook", "The guard is too close", "O guarda está perto demais", "El guardia está muy cerca", "La guardia è troppo vicina", "Der Wächter ist zu nah"),
    ("prompt.Desk", "{0}: search", "{0}: vasculhar", "{0}: registrar", "{0}: perquisisci", "{0}: durchsuchen"),
    ("prompt.Safe", "{0}: open the safe", "{0}: abrir o cofre", "{0}: abrir la caja fuerte", "{0}: apri la cassaforte", "{0}: Safe öffnen"),
    ("prompt.Locker", "{0}: hide", "{0}: esconder-se", "{0}: esconderse", "{0}: nasconditi", "{0}: verstecken"),
    ("prompt.Rack", "{0}: wear ({1})", "{0}: vestir ({1})", "{0}: ponerse ({1})", "{0}: indossa ({1})", "{0}: anziehen ({1})"),
    ("prompt.Switch", "{0}: light off", "{0}: apagar a luz", "{0}: apagar la luz", "{0}: spegni la luce", "{0}: Licht aus"),
    ("prompt.Switch.on", "{0}: light on", "{0}: acender a luz", "{0}: encender la luz", "{0}: accendi la luce", "{0}: Licht an"),
    ("prompt.leave", "{0}: come out", "{0}: sair", "{0}: salir", "{0}: esci", "{0}: herauskommen"),
    ("prompt.tap", "Tap", "Toque", "Toca", "Tocca", "Tippen"),
    ("prompt.stairs", "{0}/{1}: stairs", "{0}/{1}: escada", "{0}/{1}: escalera", "{0}/{1}: scale", "{0}/{1}: Treppe"),
    ("prompt.stairs.touch", "Up or down: stairs", "Cima ou baixo: escada", "Arriba o abajo: escalera", "Su o giù: scale", "Hoch oder runter: Treppe"),
    ("prompt.elevator", "{0}/{1}: elevator (hold)", "{0}/{1}: elevador (segure)", "{0}/{1}: ascensor (mantén)", "{0}/{1}: ascensore (tieni)", "{0}/{1}: Aufzug (halten)"),
    ("prompt.elevator.touch", "Hold up or down: elevator", "Segure para cima ou baixo: elevador", "Mantén arriba o abajo: ascensor", "Tieni su o giù: ascensore", "Hoch oder runter halten: Aufzug"),

    // Mission messages.
    ("mission.nothing", "Nothing here", "Nada aqui", "Nada aquí", "Niente qui", "Nichts hier"),
    ("mission.paper.1", "One paper is missing. The guards are getting nervous.", "Falta um papel na mesa. Os guardas estão ficando nervosos.", "Falta un papel. Los guardias se están poniendo nerviosos.", "Manca un documento. Le guardie si stanno innervosendo.", "Ein Papier fehlt. Die Wächter werden nervös."),
    ("mission.paper.2", "Two are missing. They search every floor and see farther.", "Faltam dois. Eles vasculham todos os andares e enxergam mais longe.", "Faltan dos. Recorren todas las plantas y ven más lejos.", "Ne mancano due. Controllano ogni piano e vedono più lontano.", "Zwei fehlen. Sie durchsuchen jede Etage und sehen weiter."),
    ("mission.lockdown", "THEY KNOW. Hide!", "ELES SABEM. Suma!", "LO SABEN. ¡Escóndete!", "LO SANNO. Nasconditi!", "SIE WISSEN ES. Versteck dich!"),
    ("mission.witness", "{0} saw you and is calling security!", "{0} viu você e está chamando a segurança!", "¡{0} te vio y llama a seguridad!", "{0} ti ha visto e chiama la sicurezza!", "{0} hat dich gesehen und ruft die Security!"),
    ("mission.spy", "It was {0} all along, and is coming for you!", "Era {0} o tempo todo. E vem atrás de você!", "Era {0} desde el principio. ¡Y viene a por ti!", "Era {0} fin dall'inizio. E viene a prenderti!", "Es war die ganze Zeit {0}. Und kommt dich holen!"),
    ("mission.alarm", "Your cover is blown! Break the line of sight, hide, or change clothes.", "Seu disfarce caiu! Saia da linha de visão, esconda-se ou troque de roupa.", "¡Te han descubierto! Sal de su vista, escóndete o cámbiate de ropa.", "La copertura è saltata! Esci dalla vista, nasconditi o cambiati.", "Du bist aufgeflogen! Raus aus dem Blickfeld, versteck dich oder zieh dich um."),
    ("bark.odd.1", "Hm?", "Hã?", "¿Eh?", "Mh?", "Hm?"),
    ("bark.odd.2", "Who is that?", "Quem é aquele?", "¿Quién es ese?", "E quello chi è?", "Wer ist das?"),
    ("bark.odd.3", "That looks odd.", "Que estranho.", "Qué raro.", "Che strano.", "Komisch."),
    ("bark.alarm.1", "Stop right there!", "Parado aí!", "¡Alto ahí!", "Fermo lì!", "Stehen bleiben!"),
    ("bark.alarm.2", "Intruder!", "Intruso!", "¡Intruso!", "Intruso!", "Eindringling!"),
    ("bark.alarm.3", "Hey, you!", "Ei, você!", "¡Eh, tú!", "Ehi, tu!", "He, du da!"),
    ("bark.lost.1", "Must have been the wind.", "Deve ter sido o vento.", "Habrá sido el viento.", "Sarà stato il vento.", "War wohl der Wind."),
    ("bark.lost.2", "I need a vacation.", "Preciso de férias.", "Necesito vacaciones.", "Mi serve una vacanza.", "Ich brauche Urlaub."),
    ("bark.lost.3", "Gone. Typical.", "Sumiu. Típico.", "Se fue. Típico.", "Sparito. Tipico.", "Weg. Typisch."),


    // Results.
    ("end.Completed", "Contract fulfilled", "Contrato cumprido", "Contrato cumplido", "Contratto concluso", "Auftrag erfüllt"),
    ("end.Captured", "Captured", "Capturado", "Capturado", "Catturato", "Gefasst"),
    ("end.CaughtBySpy", "The spy got you", "O espião pegou você", "El espía te atrapó", "La spia ti ha preso", "Der Spion hat dich"),
    ("end.Captured.help", "The guards show you the door, and not politely. Doors and lockers break their line of sight.", "Os guardas mostram a porta da rua, e sem gentileza. Portas e armários quebram a linha de visão.", "Los guardias te enseñan la puerta, y sin amabilidad. Las puertas y las taquillas cortan su línea de visión.", "Le guardie ti accompagnano alla porta, e non con gentilezza. Porte e armadietti interrompono la loro visuale.", "Die Wächter zeigen dir die Tür, und nicht höflich. Türen und Spinde unterbrechen ihre Sicht."),
    ("end.CaughtBySpy.help", "The papers are gone, and so are you. Hide before the spy sees you, or send the spy the wrong way with a noise.", "Os papéis se foram, e você também. Esconda-se antes que o espião veja você, ou mande-o para o lado errado com um barulho.", "Los papeles se han ido, y tú también. Escóndete antes de que el espía te vea, o mándalo por otro lado con un ruido.", "I documenti sono spariti, e anche tu. Nasconditi prima che la spia ti veda, o mandala dalla parte sbagliata con un rumore.", "Die Papiere sind weg, und du auch. Versteck dich, bevor der Spion dich sieht, oder lock ihn mit Lärm in die falsche Richtung."),
    ("result.time", "Time: {0} (par {1})", "Tempo: {0} (alvo {1})", "Tiempo: {0} (objetivo {1})", "Tempo: {0} (da battere {1})", "Zeit: {0} (Ziel {1})"),
    ("result.papers", "Papers: {0}/{1}", "Papéis: {0}/{1}", "Papeles: {0}/{1}", "Documenti: {0}/{1}", "Papiere: {0}/{1}"),
    ("result.alarms", "Alarms before the last paper: {0}", "Alarmes antes do último papel: {0}", "Alarmas antes del último papel: {0}", "Allarmi prima dell'ultimo documento: {0}", "Alarme vor dem letzten Papier: {0}"),
    ("result.star.done", "Contract fulfilled", "Contrato cumprido", "Contrato cumplido", "Contratto concluso", "Auftrag erfüllt"),
    ("result.star.ghost", "Not a trace", "Sem deixar rastro", "Sin dejar rastro", "Senza tracce", "Keine Spuren"),
    ("result.star.fast", "Under par time", "Abaixo do tempo", "Bajo el tiempo", "Sotto il tempo", "Unter der Zielzeit"),
    ("result.newBest", "New best time!", "Novo melhor tempo!", "¡Nuevo mejor tiempo!", "Nuovo miglior tempo!", "Neue Bestzeit!"),
    ("result.unlocked", "New contract: {0}", "Novo contrato: {0}", "Nuevo contrato: {0}", "Nuovo contratto: {0}", "Neuer Auftrag: {0}"),
    ("result.quickNote", "Quick missions do not earn stars.", "Missões rápidas não dão estrelas.", "Las misiones rápidas no dan estrellas.", "Le missioni veloci non danno stelle.", "Schnelle Missionen geben keine Sterne."),
    ("result.next", "Next: {0}", "Próximo: {0}", "Siguiente: {0}", "Prossimo: {0}", "Weiter: {0}"),
    ("result.retry", "Play again", "Jogar de novo", "Jugar de nuevo", "Gioca ancora", "Nochmal spielen"),
    ("result.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    // Quick mission.
    ("quick.title", "Quick mission", "Missão rápida", "Misión rápida", "Missione veloce", "Schnelle Mission"),
    ("quick.contract", "Building", "Prédio", "Edificio", "Edificio", "Gebäude"),
    ("quick.contract.help", "Any building you have unlocked in the campaign.", "Qualquer prédio que você já liberou na campanha.", "Cualquier edificio que hayas desbloqueado en la campaña.", "Qualsiasi edificio sbloccato nella campagna.", "Jedes Gebäude, das du in der Kampagne freigeschaltet hast."),
    ("quick.guards", "Guards", "Guardas", "Guardias", "Guardie", "Wächter"),
    ("quick.guards.help", "Relaxed guards are slow and short-sighted. Alert ones see far and lose patience quickly.", "Guardas relaxados são lentos e enxergam pouco. Os alertas veem longe e perdem a paciência rápido.", "Los guardias relajados son lentos y ven poco. Los alerta ven lejos y pierden pronto la paciencia.", "Le guardie rilassate sono lente e vedono poco. Quelle all'erta vedono lontano e perdono presto la pazienza.", "Entspannte Wächter sind langsam und kurzsichtig. Wachsame sehen weit und verlieren schnell die Geduld."),
    ("quick.papers", "Papers", "Papéis", "Papeles", "Documenti", "Papiere"),
    ("quick.papers.help", "More papers mean a longer mission and sharper guards.", "Mais papéis significam uma missão mais longa e guardas mais atentos.", "Más papeles significan una misión más larga y guardias más atentos.", "Più documenti significano una missione più lunga e guardie più attente.", "Mehr Papiere heißt eine längere Mission und wachsamere Wächter."),
    ("quick.dark", "Lights out", "Luzes apagadas", "Luces apagadas", "Luci spente", "Licht aus"),
    ("quick.dark.help", "You only see what is near you. The guards carry flashlights.", "Você só vê o que está perto. Os guardas levam lanternas.", "Solo ves lo que tienes cerca. Los guardias llevan linternas.", "Vedi solo ciò che ti è vicino. Le guardie portano torce.", "Du siehst nur, was in der Nähe ist. Die Wächter tragen Taschenlampen."),
    ("quick.start", "Start", "Começar", "Empezar", "Inizia", "Starten"),
    ("quick.start.help", "The spy and the papers change every time.", "O espião e os papéis mudam a cada vez.", "El espía y los papeles cambian cada vez.", "La spia e i documenti cambiano ogni volta.", "Der Spion und die Papiere ändern sich jedes Mal."),
    ("quick.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("quick.back.help", "Your choices are remembered.", "Suas escolhas ficam guardadas.", "Tus elecciones se recuerdan.", "Le tue scelte vengono ricordate.", "Deine Auswahl wird gespeichert."),
    ("guards.Relaxed", "Relaxed", "Relaxados", "Relajados", "Rilassate", "Entspannt"),
    ("guards.Normal", "Normal", "Normais", "Normales", "Normali", "Normal"),
    ("guards.Alert", "Alert", "Alertas", "Alerta", "All'erta", "Wachsam"),
};

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "TheCounterspy", "Content", "Lang");
Directory.CreateDirectory(folder);

var seen = new HashSet<string>();
foreach (var entry in texts)
{
    if (!seen.Add(entry.Key))
    {
        throw new InvalidOperationException($"Duplicate key: {entry.Key}");
    }
}

// Keep accents readable in the files instead of \u00e9 escapes.
var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
for (var language = 0; language < codes.Length; language++)
{
    var table = new Dictionary<string, string>();
    foreach (var entry in texts)
    {
        table[entry.Key] = language switch
        {
            0 => entry.En,
            1 => entry.Pt,
            2 => entry.Es,
            3 => entry.It,
            _ => entry.De,
        };
    }

    var path = Path.Combine(folder, $"{codes[language]}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(table, options) + "\n");
    Console.WriteLine($"{path}: {table.Count} texts");
}
