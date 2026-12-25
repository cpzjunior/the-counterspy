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
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),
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
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),

    // Main menu.
    ("menu.subtitle", "Infiltrate. Disguise. Discover.", "Infiltre. Disfarce. Descubra.", "Infíltrate. Disfrázate. Descubre.", "Infiltrati. Travestiti. Scopri.", "Einschleusen. Verkleiden. Enttarnen."),
    ("menu.campaign", "Campaign", "Campanha", "Campaña", "Campagna", "Kampagne"),
    ("menu.quickMission", "Quick mission", "Missão rápida", "Misión rápida", "Missione veloce", "Schnelle Mission"),
    ("theme.Noir", "Noir", "Noir", "Noir", "Noir", "Noir"),
    ("controls.keyboard", "A/D or arrows: walk  ·  Shift: run  ·  W/S: stairs, elevator  ·  E: use  ·  F: accuse  ·  Tab: dossier  ·  Esc: pause", "A/D ou setas: andar  ·  Shift: correr  ·  W/S: escada, elevador  ·  E: usar  ·  F: acusar  ·  Tab: dossiê  ·  Esc: pausa", "A/D o flechas: andar  ·  Shift: correr  ·  W/S: escalera, ascensor  ·  E: usar  ·  F: acusar  ·  Tab: expediente  ·  Esc: pausa", "A/D o frecce: cammina  ·  Shift: corri  ·  W/S: scale, ascensore  ·  E: usa  ·  F: accusa  ·  Tab: dossier  ·  Esc: pausa", "A/D oder Pfeile: gehen  ·  Shift: rennen  ·  W/S: Treppe, Aufzug  ·  E: benutzen  ·  F: anklagen  ·  Tab: Akte  ·  Esc: Pause"),
    ("controls.gamepad", "Gamepad  -  Stick: walk, stairs  ·  RB: run  ·  A: use  ·  X: accuse  ·  Y: dossier  ·  Start: pause", "Controle  -  Analógico: andar, escada  ·  RB: correr  ·  A: usar  ·  X: acusar  ·  Y: dossiê  ·  Start: pausa", "Mando  -  Stick: andar, escalera  ·  RB: correr  ·  A: usar  ·  X: acusar  ·  Y: expediente  ·  Start: pausa", "Gamepad  -  Levetta: cammina, scale  ·  RB: corri  ·  A: usa  ·  X: accusa  ·  Y: dossier  ·  Start: pausa", "Gamepad  -  Stick: gehen, Treppe  ·  RB: rennen  ·  A: benutzen  ·  X: anklagen  ·  Y: Akte  ·  Start: Pause"),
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
    ("campaign.case", "{0} suspects, {1} clues", "{0} suspeitos, {1} pistas", "{0} sospechosos, {1} pistas", "{0} sospetti, {1} indizi", "{0} Verdächtige, {1} Hinweise"),
    ("campaign.par", "Par time: {0}", "Tempo-alvo: {0}", "Tiempo objetivo: {0}", "Tempo da battere: {0}", "Zielzeit: {0}"),
    ("campaign.bestTime", "Best time: {0}", "Melhor tempo: {0}", "Mejor tiempo: {0}", "Miglior tempo: {0}", "Bestzeit: {0}"),

    // Contracts: name, description (campaign screen), help and story (briefing), epilogue.
    ("contract.Startup", "The Startup", "A Startup", "La Startup", "La Startup", "Das Start-up"),
    ("contract.Agency", "The Agency", "A Agência", "La Agencia", "L'Agenzia", "Die Agentur"),
    ("contract.Bank", "The Bank", "O Banco", "El Banco", "La Banca", "Die Bank"),
    ("contract.Laboratory", "The Laboratory", "O Laboratório", "El Laboratorio", "Il Laboratorio", "Das Labor"),
    ("contract.Tower", "The Tower", "A Torre", "La Torre", "La Torre", "Der Turm"),
    ("contract.Headquarters", "Headquarters", "O Quartel-General", "El Cuartel General", "Quartier Generale", "Das Hauptquartier"),
    ("contract.Startup.description", "Someone is selling the app before it exists. One sleepy guard, no locked doors.", "Alguém está vendendo o aplicativo antes de ele existir. Um guarda sonolento, nenhuma área proibida.", "Alguien vende la aplicación antes de que exista. Un guardia dormilón y ninguna zona prohibida.", "Qualcuno vende l'app prima ancora che esista. Una guardia assonnata, nessuna area vietata.", "Jemand verkauft die App, bevor es sie gibt. Ein schläfriger Wächter, keine Sperrzonen."),
    ("contract.Agency.description", "The slogans leak a day early. Offices are for employees: dress like one.", "Os slogans vazam um dia antes. Escritório é para funcionário: vista-se como um.", "Los eslóganes se filtran un día antes. Las oficinas son para empleados: vístete como uno.", "Gli slogan escono un giorno prima. Gli uffici sono per i dipendenti: vestiti come loro.", "Die Slogans sickern einen Tag zu früh durch. Büros sind für Angestellte: Zieh dich so an."),
    ("contract.Bank.description", "Vault plans are for sale. Guards change floors here, but they never take the elevator.", "A planta do cofre está à venda. Aqui os guardas trocam de andar, mas nunca usam o elevador.", "Los planos de la caja fuerte están en venta. Aquí los guardias cambian de planta, pero nunca usan el ascensor.", "Le piante del caveau sono in vendita. Qui le guardie cambiano piano, ma non prendono mai l'ascensore.", "Tresorpläne stehen zum Verkauf. Hier wechseln die Wächter die Etage, aber nie mit dem Aufzug."),
    ("contract.Laboratory.description", "A formula walks out the door every week. The cameras never blink.", "Uma fórmula sai pela porta toda semana. As câmeras nunca piscam.", "Cada semana sale una fórmula por la puerta. Las cámaras nunca parpadean.", "Ogni settimana una formula esce dalla porta. Le telecamere non battono ciglio.", "Jede Woche spaziert eine Formel hinaus. Die Kameras blinzeln nie."),
    ("contract.Tower.description", "The spy knows you are coming and planted evidence. One clue is a lie.", "O espião sabe que você vem e plantou provas. Uma das pistas é mentira.", "El espía sabe que vienes y colocó pruebas falsas. Una pista miente.", "La spia sa che stai arrivando e ha lasciato prove false. Un indizio mente.", "Der Spion weiß, dass du kommst, und hat Beweise gefälscht. Ein Hinweis lügt."),
    ("contract.Headquarters.description", "The people behind it all. Lights out, veteran guards, and a spy who will not wait to be arrested.", "Quem está por trás de tudo. Luzes apagadas, guardas veteranos e um espião que não vai esperar a prisão.", "Quienes están detrás de todo. Luces apagadas, guardias veteranos y un espía que no esperará a que lo detengan.", "Chi sta dietro a tutto. Luci spente, guardie veterane e una spia che non aspetterà l'arresto.", "Die Leute hinter allem. Licht aus, erfahrene Wächter und ein Spion, der nicht auf die Festnahme wartet."),
    ("contract.Startup.help", "Search the desks with the yellow sign. Walk near the employees to note their details, and open the dossier to compare. When only one fits, stand next to them and accuse. Do not search or run in front of the guard.", "Vasculhe as mesas com o sinal amarelo. Passe perto dos funcionários para anotar os detalhes e abra o dossiê para comparar. Quando só um combinar, pare ao lado e acuse. Não vasculhe nem corra na frente do guarda.", "Registra las mesas con la señal amarilla. Pasa cerca de los empleados para anotar sus detalles y abre el expediente para comparar. Cuando solo uno encaje, ponte a su lado y acusa. No registres ni corras delante del guardia.", "Perquisisci le scrivanie con il segno giallo. Passa vicino ai dipendenti per annotare i dettagli e apri il dossier per confrontarli. Quando ne resta uno solo, mettiti accanto e accusalo. Non perquisire e non correre davanti alla guardia.", "Durchsuche die Tische mit dem gelben Zeichen. Geh nah an Angestellten vorbei, um Details zu notieren, und vergleiche in der Akte. Passt nur noch eine Person, stell dich daneben und klage an. Nicht vor dem Wächter suchen oder rennen."),
    ("contract.Agency.help", "The stripe under the ceiling shows who belongs in a room. Change clothes at a rack, out of sight, and guards will not mind you there. Lockers hide you.", "A faixa sob o teto mostra quem pode estar na sala. Troque de roupa em uma arara, longe dos olhares, e os guardas não vão se importar. Armários escondem você.", "La franja bajo el techo indica quién puede estar en la sala. Cámbiate en un perchero, sin que te vean, y los guardias no te molestarán. Las taquillas te esconden.", "La fascia sotto il soffitto indica chi può stare in una stanza. Cambiati a un appendiabiti, senza farti vedere, e le guardie non ti baderanno. Gli armadietti ti nascondono.", "Der Streifen unter der Decke zeigt, wer in den Raum darf. Zieh dich ungesehen an einer Garderobe um, dann stören sich die Wächter nicht an dir. Spinde verstecken dich."),
    ("contract.Bank.help", "Hold up or down at the elevator to call it and to ride. Red zones are for security only, and real guards recognize a false colleague up close.", "Segure para cima ou para baixo no elevador para chamar e para andar nele. Zonas vermelhas são só da segurança, e guardas de verdade reconhecem um falso colega de perto.", "Mantén arriba o abajo en el ascensor para llamarlo y para viajar. Las zonas rojas son solo de seguridad, y los guardias de verdad reconocen de cerca a un falso colega.", "Tieni premuto su o giù all'ascensore per chiamarlo e per salire. Le zone rosse sono solo per la sicurezza, e le vere guardie riconoscono da vicino un falso collega.", "Halte am Aufzug hoch oder runter, um ihn zu rufen und zu fahren. Rote Zonen sind nur für die Security, und echte Wächter erkennen falsche Kollegen aus der Nähe."),
    ("contract.Laboratory.help", "Cameras sweep the floor and judge you like a guard would. Wear the lab coat in blue zones and wait for the camera to look away before you search.", "Câmeras varrem o chão e julgam você como um guarda faria. Use o jaleco nas zonas azuis e espere a câmera virar antes de vasculhar.", "Las cámaras barren el suelo y te juzgan como un guardia. Usa la bata en las zonas azules y espera a que la cámara mire a otro lado antes de registrar.", "Le telecamere spazzano il pavimento e ti giudicano come una guardia. Indossa il camice nelle zone blu e aspetta che la telecamera si giri prima di perquisire.", "Kameras schwenken über den Boden und urteilen wie ein Wächter. Trag in blauen Zonen den Kittel und warte vor dem Suchen, bis die Kamera wegschaut."),
    ("contract.Tower.help", "Two clues will contradict each other: one was planted. The dossier only clears a suspect who contradicts two clues, because the spy contradicts exactly one.", "Duas pistas vão se contradizer: uma foi plantada. O dossiê só descarta quem contradiz duas pistas, porque o espião contradiz exatamente uma.", "Dos pistas se contradirán: una es falsa. El expediente solo descarta a quien contradice dos pistas, porque el espía contradice exactamente una.", "Due indizi si contraddiranno: uno è falso. Il dossier scagiona solo chi contraddice due indizi, perché la spia ne contraddice esattamente uno.", "Zwei Hinweise widersprechen sich: Einer ist gefälscht. Die Akte entlastet nur, wer zwei Hinweisen widerspricht, denn der Spion widerspricht genau einem."),
    ("contract.Headquarters.help", "You only see what the light reaches, but flashlights give the guards away. The spy throws a smoke bomb and runs for the street: run after them and touch them.", "Você só vê o que a luz alcança, mas as lanternas entregam os guardas. O espião joga uma bomba de fumaça e corre para a rua: corra atrás e encoste nele.", "Solo ves lo que alcanza la luz, pero las linternas delatan a los guardias. El espía lanza una bomba de humo y corre a la calle: persíguelo y tócalo.", "Vedi solo dove arriva la luce, ma le torce tradiscono le guardie. La spia lancia una bomba fumogena e scappa in strada: inseguila e toccala.", "Du siehst nur, was das Licht erreicht, aber Taschenlampen verraten die Wächter. Der Spion wirft eine Rauchbombe und rennt zur Straße: Lauf hinterher und berühre ihn."),
    ("briefing.Startup", "\"Our competitor launched our idea. Twice.\" The founder looks very young and very tired. \"One of my four people is talking. Walk in as a visitor, find out who, and walk out again.\"", "\"O concorrente lançou a nossa ideia. Duas vezes.\" O fundador parece muito jovem e muito cansado. \"Uma das minhas quatro pessoas está falando demais. Entre como visitante, descubra quem é e saia.\"", "\"La competencia lanzó nuestra idea. Dos veces.\" El fundador parece muy joven y muy cansado. \"Una de mis cuatro personas habla demasiado. Entra como visitante, averigua quién es y vuelve a salir.\"", "\"La concorrenza ha lanciato la nostra idea. Due volte.\" Il fondatore sembra molto giovane e molto stanco. \"Una delle mie quattro persone parla troppo. Entra come visitatore, scopri chi è ed esci.\"", "\"Die Konkurrenz hat unsere Idee herausgebracht. Zweimal.\" Der Gründer wirkt sehr jung und sehr müde. \"Eine meiner vier Personen redet. Geh als Besucher hinein, finde heraus, wer, und geh wieder hinaus.\""),
    ("briefing.Agency", "An advertising agency hears its own slogans on a rival's radio spot. \"Nobody must know we hired you. Not even security. There are overalls in the lobby and a shirt upstairs. We never spoke.\"", "Uma agência de publicidade ouve os próprios slogans no comercial de um rival. \"Ninguém pode saber que contratamos você. Nem a segurança. Há um macacão no saguão e uma camisa lá em cima. Nunca conversamos.\"", "Una agencia de publicidad oye sus eslóganes en el anuncio de un rival. \"Nadie debe saber que te contratamos. Ni siquiera seguridad. Hay un mono en el vestíbulo y una camisa arriba. Nunca hablamos.\"", "Un'agenzia pubblicitaria sente i propri slogan nello spot di un rivale. \"Nessuno deve sapere che ti abbiamo assunto. Nemmeno la sicurezza. C'è una tuta nell'atrio e una camicia di sopra. Non ci siamo mai parlati.\"", "Eine Werbeagentur hört ihre eigenen Slogans im Spot der Konkurrenz. \"Niemand darf wissen, dass wir dich beauftragt haben. Auch nicht die Security. Im Foyer hängt ein Overall, oben ein Hemd. Wir haben nie gesprochen.\""),
    ("briefing.Bank", "The bank found a drawing of its vault in an online auction. Starting price: rather low. The director is more offended by the price than by the drawing.", "O banco encontrou um desenho do próprio cofre em um leilão na internet. Lance inicial: bem baixo. O diretor está mais ofendido com o preço do que com o desenho.", "El banco encontró un dibujo de su caja fuerte en una subasta en línea. Precio inicial: bastante bajo. Al director le ofende más el precio que el dibujo.", "La banca ha trovato un disegno del suo caveau in un'asta online. Prezzo di partenza: piuttosto basso. Il direttore è più offeso dal prezzo che dal disegno.", "Die Bank fand eine Zeichnung ihres Tresors in einer Online-Auktion. Startpreis: ziemlich niedrig. Den Direktor kränkt der Preis mehr als die Zeichnung."),
    ("briefing.Laboratory", "Three buyers already own the \"unique\" formula of this laboratory. The head of research installed cameras everywhere and is now afraid of them. \"Please look like you belong here.\"", "Três compradores já têm a fórmula \"única\" deste laboratório. A chefe de pesquisa instalou câmeras por toda parte e agora tem medo delas. \"Por favor, pareça alguém daqui.\"", "Tres compradores ya tienen la fórmula \"única\" de este laboratorio. La jefa de investigación instaló cámaras por todas partes y ahora les tiene miedo. \"Por favor, parece alguien de aquí.\"", "Tre acquirenti possiedono già la formula \"unica\" di questo laboratorio. La capo ricerca ha installato telecamere ovunque e ora ne ha paura. \"Per favore, sembra uno di noi.\"", "Drei Käufer besitzen schon die \"einzigartige\" Formel dieses Labors. Die Forschungsleiterin hat überall Kameras aufgehängt und fürchtet sich jetzt vor ihnen. \"Bitte sieh aus, als gehörtest du hierher.\""),
    ("briefing.Tower", "Four contracts, four spies, and all of them paid from the same tower. Somebody there has read your file. They left you a present: evidence, neatly labeled, and one piece of it false.", "Quatro contratos, quatro espiões, todos pagos pela mesma torre. Alguém lá leu a sua ficha. E deixou um presente: provas, bem etiquetadas, e uma delas falsa.", "Cuatro contratos, cuatro espías, y a todos les pagaba la misma torre. Alguien allí leyó tu ficha. Te dejó un regalo: pruebas bien etiquetadas, y una de ellas falsa.", "Quattro contratti, quattro spie, tutte pagate dalla stessa torre. Qualcuno lì ha letto il tuo fascicolo. Ti ha lasciato un regalo: prove ben etichettate, e una di esse è falsa.", "Vier Aufträge, vier Spione, alle bezahlt aus demselben Turm. Jemand dort hat deine Akte gelesen und dir ein Geschenk dagelassen: Beweise, ordentlich beschriftet, einer davon falsch."),
    ("briefing.Headquarters", "No client this time. The trail ends at a building with no name and no lights. Whoever recruits the spies works here, pretending to be staff. End it tonight.", "Desta vez não há cliente. A trilha termina em um prédio sem nome e sem luz. Quem recruta os espiões trabalha aqui, fingindo ser funcionário. Acabe com isso hoje.", "Esta vez no hay cliente. El rastro termina en un edificio sin nombre y sin luces. Quien recluta a los espías trabaja aquí, fingiendo ser empleado. Termínalo esta noche.", "Stavolta non c'è cliente. La pista finisce in un edificio senza nome e senza luci. Chi recluta le spie lavora qui, fingendosi un dipendente. Chiudila stanotte.", "Diesmal gibt es keinen Kunden. Die Spur endet an einem Gebäude ohne Namen und ohne Licht. Wer die Spione anwirbt, arbeitet hier, getarnt als Angestellter. Beende es heute Nacht."),
    ("epilogue.Startup", "The founder pays you in shares. You ask for money.", "O fundador quer pagar com ações. Você pede dinheiro.", "El fundador quiere pagarte en acciones. Tú pides dinero.", "Il fondatore vuole pagarti in azioni. Tu chiedi denaro.", "Der Gründer will dich in Anteilen bezahlen. Du bittest um Geld."),
    ("epilogue.Agency", "The next campaign is called \"Trust\". Nobody at the agency laughs.", "A próxima campanha se chama \"Confiança\". Ninguém na agência ri.", "La próxima campaña se llama \"Confianza\". En la agencia nadie se ríe.", "La prossima campagna si chiama \"Fiducia\". In agenzia nessuno ride.", "Die nächste Kampagne heißt \"Vertrauen\". In der Agentur lacht niemand."),
    ("epilogue.Bank", "The vault gets a new lock, and the auction a very bad review.", "O cofre ganha uma fechadura nova, e o leilão, uma avaliação péssima.", "La caja fuerte recibe una cerradura nueva, y la subasta, una reseña pésima.", "Il caveau riceve una serratura nuova, e l'asta una pessima recensione.", "Der Tresor bekommt ein neues Schloss und die Auktion eine sehr schlechte Bewertung."),
    ("epilogue.Laboratory", "The formula stays home at last. The cameras leave: the head of research sleeps better without them.", "A fórmula enfim fica em casa. As câmeras saem: a chefe dorme melhor sem elas.", "La fórmula por fin se queda en casa. Las cámaras se van: la jefa duerme mejor sin ellas.", "La formula finalmente resta a casa. Le telecamere se ne vanno: la capo dorme meglio senza.", "Die Formel bleibt endlich zu Hause. Die Kameras gehen: Die Chefin schläft ohne sie besser."),
    ("epilogue.Tower", "In the spy's drawer lies an address without a name. You know where to go next.", "Na gaveta do espião há um endereço sem nome. Você já sabe aonde ir.", "En el cajón del espía hay una dirección sin nombre. Ya sabes adónde ir.", "Nel cassetto della spia c'è un indirizzo senza nome. Sai già dove andare.", "In der Schublade des Spions liegt eine Adresse ohne Namen. Du weißt, wohin es geht."),
    ("epilogue.Headquarters", "The lights go on. For the first time in years, nobody is watching you. Probably.", "As luzes se acendem. Pela primeira vez em anos, ninguém está observando você. Provavelmente.", "Se encienden las luces. Por primera vez en años, nadie te vigila. Probablemente.", "Le luci si accendono. Per la prima volta da anni nessuno ti osserva. Probabilmente.", "Das Licht geht an. Zum ersten Mal seit Jahren beobachtet dich niemand. Vermutlich."),
    ("briefing.number", "Contract {0}", "Contrato {0}", "Contrato {0}", "Contratto {0}", "Auftrag {0}"),
    ("briefing.goal", "{0} suspects, {1} clues. Par time: {2}. Best result: no alarm and no innocent accused.", "{0} suspeitos, {1} pistas. Tempo-alvo: {2}. Melhor resultado: nenhum alarme e nenhum inocente acusado.", "{0} sospechosos, {1} pistas. Tiempo objetivo: {2}. Mejor resultado: ninguna alarma y ningún inocente acusado.", "{0} sospetti, {1} indizi. Tempo da battere: {2}. Risultato migliore: nessun allarme e nessun innocente accusato.", "{0} Verdächtige, {1} Hinweise. Zielzeit: {2}. Bestes Ergebnis: kein Alarm und keine falsche Anklage."),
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
    ("outfit.Cleaner.help", "May enter offices, but not search them.", "Pode entrar nos escritórios, mas não vasculhar.", "Puede entrar en las oficinas, pero no registrar.", "Può entrare negli uffici, ma non perquisire.", "Darf in Büros, aber dort nichts durchsuchen."),
    ("outfit.Office.help", "Searching a desk looks like work.", "Vasculhar uma mesa parece trabalho.", "Registrar una mesa parece trabajo.", "Perquisire una scrivania sembra lavoro.", "Am Tisch suchen sieht nach Arbeit aus."),
    ("outfit.Technician.help", "Opens the technical areas.", "Abre as áreas técnicas.", "Abre las zonas técnicas.", "Apre le aree tecniche.", "Öffnet die Technikbereiche."),
    ("outfit.Guard.help", "Goes anywhere. Keep away from real guards.", "Entra em tudo. Longe dos guardas de verdade.", "Entra en todo. Lejos de los guardias reales.", "Entra ovunque. Lontano dalle vere guardie.", "Darf überall hin. Fern von echten Wächtern."),

    // Mission bar and prompts.
    ("objective.clues", "Search the desks ({0}/{1})", "Vasculhe as mesas ({0}/{1})", "Registra las mesas ({0}/{1})", "Perquisisci i tavoli ({0}/{1})", "Tische durchsuchen ({0}/{1})"),
    ("objective.accuse", "Find and accuse the spy", "Encontre e acuse o espião", "Encuentra y acusa al espía", "Trova e accusa la spia", "Spion finden und anklagen"),
    ("objective.pursuit", "Catch the spy!", "Pegue o espião!", "¡Atrapa al espía!", "Prendi la spia!", "Schnapp den Spion!"),
    ("objective.leave", "Get back to the exit", "Volte para a saída", "Vuelve a la salida", "Torna all'uscita", "Zurück zum Ausgang"),
    ("hud.par", "par {0}", "alvo {0}", "meta {0}", "limite {0}", "Ziel {0}"),
    ("hud.suspicion", "Suspicion", "Suspeita", "Sospecha", "Sospetto", "Verdacht"),
    ("hud.alarm", "ALARM: get out of sight", "ALARME: suma de vista", "ALARMA: desaparece", "ALLARME: sparisci", "ALARM: verschwinde"),
    ("hud.wanted", "Wanted {0}", "Procurado {0}", "Buscado {0}", "Ricercato {0}", "Gesucht {0}"),
    ("odd.Trespassing", "You do not belong here", "Você não devia estar aqui", "No deberías estar aquí", "Non dovresti essere qui", "Du gehörst nicht hierher"),
    ("odd.Wanted", "They know this outfit", "Conhecem essa roupa", "Conocen esa ropa", "Conoscono quei vestiti", "Diese Kleidung ist bekannt"),
    ("odd.Tampering", "They see you snooping", "Estão vendo você mexer", "Te ven husmeando", "Ti vedono frugare", "Man sieht dich schnüffeln"),
    ("odd.Running", "Why are you running?", "Por que a correria?", "¿Por qué corres?", "Perché corri?", "Warum rennst du?"),
    ("odd.Impostor", "This guard knows the team", "Este guarda conhece a equipe", "Este guardia conoce al equipo", "Questa guardia conosce tutti", "Er kennt seine Kollegen"),
    ("prompt.Desk", "{0}: search", "{0}: vasculhar", "{0}: registrar", "{0}: perquisisci", "{0}: durchsuchen"),
    ("prompt.Locker", "{0}: hide", "{0}: esconder-se", "{0}: esconderse", "{0}: nasconditi", "{0}: verstecken"),
    ("prompt.Rack", "{0}: wear ({1})", "{0}: vestir ({1})", "{0}: ponerse ({1})", "{0}: indossa ({1})", "{0}: anziehen ({1})"),
    ("prompt.leave", "{0}: come out", "{0}: sair", "{0}: salir", "{0}: esci", "{0}: herauskommen"),
    ("prompt.accuse", "{0}: accuse {1}", "{0}: acusar {1}", "{0}: acusar a {1}", "{0}: accusa {1}", "{0}: {1} anklagen"),
    ("prompt.stairs", "{0}/{1}: stairs", "{0}/{1}: escada", "{0}/{1}: escalera", "{0}/{1}: scale", "{0}/{1}: Treppe"),
    ("prompt.elevator", "{0}/{1}: elevator (hold)", "{0}/{1}: elevador (segure)", "{0}/{1}: ascensor (mantén)", "{0}/{1}: ascensore (tieni)", "{0}/{1}: Aufzug (halten)"),

    // Mission messages.
    ("mission.nothing", "Nothing here", "Nada aqui", "Nada aquí", "Niente qui", "Nichts hier"),
    ("mission.alarm", "Your cover is blown! Break the line of sight, hide, or change clothes.", "Seu disfarce caiu! Saia da linha de visão, esconda-se ou troque de roupa.", "¡Te han descubierto! Sal de su vista, escóndete o cámbiate de ropa.", "La copertura è saltata! Esci dalla vista, nasconditi o cambiati.", "Du bist aufgeflogen! Raus aus dem Blickfeld, versteck dich oder zieh dich um."),
    ("mission.innocent", "{0} is innocent, and now everybody is looking at you.", "{0} é inocente, e agora todos estão olhando para você.", "{0} es inocente, y ahora todos te miran.", "{0} è innocente, e ora tutti ti guardano.", "{0} ist unschuldig, und jetzt schauen dich alle an."),
    ("mission.spyFlees", "{0} is the spy, and is running for the street!", "Era {0}! E está correndo para a rua!", "¡Era {0}! ¡Y corre hacia la calle!", "Era {0}! E scappa verso la strada!", "Es war {0}! Schnell, Richtung Straße!"),
    ("mission.exposed", "{0} was the spy. Now get out.", "Era {0} quem espionava. Agora saia daqui.", "Era {0} quien espiaba. Ahora sal de aquí.", "Era {0} a spiare. Ora esci di qui.", "{0} hat spioniert. Jetzt raus hier."),
    ("bark.odd.1", "Hm?", "Hã?", "¿Eh?", "Mh?", "Hm?"),
    ("bark.odd.2", "Who is that?", "Quem é aquele?", "¿Quién es ese?", "E quello chi è?", "Wer ist das?"),
    ("bark.odd.3", "That looks odd.", "Que estranho.", "Qué raro.", "Che strano.", "Komisch."),
    ("bark.alarm.1", "Stop right there!", "Parado aí!", "¡Alto ahí!", "Fermo lì!", "Stehen bleiben!"),
    ("bark.alarm.2", "Intruder!", "Intruso!", "¡Intruso!", "Intruso!", "Eindringling!"),
    ("bark.alarm.3", "Hey, you!", "Ei, você!", "¡Eh, tú!", "Ehi, tu!", "He, du da!"),
    ("bark.lost.1", "Must have been the wind.", "Deve ter sido o vento.", "Habrá sido el viento.", "Sarà stato il vento.", "War wohl der Wind."),
    ("bark.lost.2", "I need a vacation.", "Preciso de férias.", "Necesito vacaciones.", "Mi serve una vacanza.", "Ich brauche Urlaub."),
    ("bark.lost.3", "Gone. Typical.", "Sumiu. Típico.", "Se fue. Típico.", "Sparito. Tipico.", "Weg. Typisch."),

    // Dossier.
    ("dossier.title", "Dossier", "Dossiê", "Expediente", "Dossier", "Akte"),
    ("dossier.close", "{0}: close  ·  the clock is stopped", "{0}: fechar  ·  o relógio está parado", "{0}: cerrar  ·  el reloj está parado", "{0}: chiudi  ·  il tempo è fermo", "{0}: schließen  ·  die Uhr steht"),
    ("dossier.clues", "Clues {0}/{1}", "Pistas {0}/{1}", "Pistas {0}/{1}", "Indizi {0}/{1}", "Hinweise {0}/{1}"),
    ("dossier.noClues", "No clues yet. Search the desks with the yellow sign.", "Nenhuma pista ainda. Vasculhe as mesas com o sinal amarelo.", "Aún no hay pistas. Registra las mesas con la señal amarilla.", "Ancora nessun indizio. Perquisisci le scrivanie con il segno giallo.", "Noch keine Hinweise. Durchsuche die Tische mit dem gelben Zeichen."),
    ("dossier.planted", "One clue of this case is false. A suspect is cleared only by two contradictions.", "Uma pista deste caso é falsa. Só duas contradições descartam um suspeito.", "Una pista de este caso es falsa. Solo dos contradicciones descartan a un sospechoso.", "Un indizio di questo caso è falso. Solo due contraddizioni scagionano un sospetto.", "Ein Hinweis in diesem Fall ist falsch. Erst zwei Widersprüche entlasten jemanden."),
    ("dossier.help", "Green matches a clue, red contradicts one. Accuse when only one suspect is left.", "Verde combina com uma pista, vermelho contradiz. Acuse quando restar só um suspeito.", "Verde coincide con una pista, rojo la contradice. Acusa cuando quede un solo sospechoso.", "Verde combacia con un indizio, rosso lo contraddice. Accusa quando resta un solo sospetto.", "Grün passt zu einem Hinweis, Rot widerspricht. Klage an, wenn nur noch eine Person übrig ist."),
    ("dossier.unknown", "Get close to take notes", "Chegue perto para anotar", "Acércate para tomar notas", "Avvicinati per annotare", "Geh nah ran für Notizen"),
    ("status.Unknown", "Not seen", "Não visto", "Sin ver", "Non visto", "Unbekannt"),
    ("status.Suspect", "Suspect", "Suspeito", "Sospechoso", "Sospetto", "Verdächtig"),
    ("status.Cleared", "Cleared", "Descartado", "Descartado", "Scagionato", "Entlastet"),
    ("traitKind.Hair", "Hair", "Cabelo", "Pelo", "Capelli", "Haare"),
    ("traitKind.Accessory", "Wears", "Usa", "Lleva", "Indossa", "Trägt"),
    ("traitKind.Badge", "Badge", "Crachá", "Credencial", "Badge", "Ausweis"),
    ("traitKind.Habit", "Habit", "Hábito", "Hábito", "Abitudine", "Gewohnheit"),
    ("trait.HairBlack", "Black", "Preto", "Negro", "Neri", "Schwarz"),
    ("trait.HairBlond", "Blond", "Loiro", "Rubio", "Biondi", "Blond"),
    ("trait.HairRed", "Red", "Ruivo", "Pelirrojo", "Rossi", "Rot"),
    ("trait.HairGray", "Gray", "Grisalho", "Canoso", "Grigi", "Grau"),
    ("trait.AccessoryGlasses", "Glasses", "Óculos", "Gafas", "Occhiali", "Brille"),
    ("trait.AccessoryHat", "Hat", "Chapéu", "Sombrero", "Cappello", "Hut"),
    ("trait.AccessoryScarf", "Scarf", "Cachecol", "Bufanda", "Sciarpa", "Schal"),
    ("trait.AccessoryHeadphones", "Headphones", "Fones", "Auriculares", "Cuffie", "Kopfhörer"),
    ("trait.BadgeBlue", "Blue", "Azul", "Azul", "Blu", "Blau"),
    ("trait.BadgeGreen", "Green", "Verde", "Verde", "Verde", "Grün"),
    ("trait.BadgeYellow", "Yellow", "Amarelo", "Amarillo", "Giallo", "Gelb"),
    ("trait.BadgePurple", "Purple", "Roxo", "Morado", "Viola", "Lila"),
    ("trait.HabitCoffee", "Drinks coffee", "Toma café", "Toma café", "Beve caffè", "Trinkt Kaffee"),
    ("trait.HabitPhone", "On the phone", "No celular", "Con el móvil", "Al telefono", "Am Handy"),
    ("trait.HabitReading", "Reads", "Lê", "Lee", "Legge", "Liest"),
    ("trait.HabitWhistling", "Whistles", "Assobia", "Silba", "Fischietta", "Pfeift"),
    ("clue.HairBlack", "A black hair on the keyboard.", "Um fio de cabelo preto no teclado.", "Un pelo negro en el teclado.", "Un capello nero sulla tastiera.", "Ein schwarzes Haar auf der Tastatur."),
    ("clue.HairBlond", "A blond hair caught in a drawer.", "Um fio de cabelo loiro preso na gaveta.", "Un pelo rubio atrapado en el cajón.", "Un capello biondo impigliato nel cassetto.", "Ein blondes Haar, in der Schublade eingeklemmt."),
    ("clue.HairRed", "A red hair on the chair.", "Um fio de cabelo ruivo na cadeira.", "Un pelo pelirrojo en la silla.", "Un capello rosso sulla sedia.", "Ein rotes Haar auf dem Stuhl."),
    ("clue.HairGray", "A gray hair between two pages.", "Um fio de cabelo grisalho entre duas páginas.", "Un pelo canoso entre dos páginas.", "Un capello grigio tra due pagine.", "Ein graues Haar zwischen zwei Seiten."),
    ("clue.AccessoryGlasses", "A receipt from an optician: new glasses.", "Um recibo da ótica: óculos novos.", "Un recibo de la óptica: gafas nuevas.", "Uno scontrino dell'ottico: occhiali nuovi.", "Eine Quittung vom Optiker: neue Brille."),
    ("clue.AccessoryHat", "The empty box of a hat.", "A caixa vazia de um chapéu.", "La caja vacía de un sombrero.", "La scatola vuota di un cappello.", "Die leere Schachtel eines Hutes."),
    ("clue.AccessoryScarf", "Red wool threads from a scarf.", "Fios de lã vermelha de um cachecol.", "Hilos de lana roja de una bufanda.", "Fili di lana rossa di una sciarpa.", "Rote Wollfäden von einem Schal."),
    ("clue.AccessoryHeadphones", "The charging cable of a pair of headphones.", "O cabo de carga de um par de fones de ouvido.", "El cable de carga de unos auriculares.", "Il cavo di ricarica di un paio di cuffie.", "Das Ladekabel eines Kopfhörers."),
    ("clue.BadgeBlue", "The log shows a blue badge at midnight.", "O registro mostra um crachá azul à meia-noite.", "El registro muestra una credencial azul a medianoche.", "Il registro mostra un badge blu a mezzanotte.", "Das Protokoll zeigt um Mitternacht einen blauen Ausweis."),
    ("clue.BadgeGreen", "The log shows a green badge at midnight.", "O registro mostra um crachá verde à meia-noite.", "El registro muestra una credencial verde a medianoche.", "Il registro mostra un badge verde a mezzanotte.", "Das Protokoll zeigt um Mitternacht einen grünen Ausweis."),
    ("clue.BadgeYellow", "The log shows a yellow badge at midnight.", "O registro mostra um crachá amarelo à meia-noite.", "El registro muestra una credencial amarilla a medianoche.", "Il registro mostra un badge giallo a mezzanotte.", "Das Protokoll zeigt um Mitternacht einen gelben Ausweis."),
    ("clue.BadgePurple", "The log shows a purple badge at midnight.", "O registro mostra um crachá roxo à meia-noite.", "El registro muestra una credencial morada a medianoche.", "Il registro mostra un badge viola a mezzanotte.", "Das Protokoll zeigt um Mitternacht einen lila Ausweis."),
    ("clue.HabitCoffee", "Coffee stains on the stolen plans.", "Manchas de café nos planos roubados.", "Manchas de café en los planos robados.", "Macchie di caffè sui progetti rubati.", "Kaffeeflecken auf den gestohlenen Plänen."),
    ("clue.HabitPhone", "A phone bill longer than the desk.", "Uma conta de celular maior que a mesa.", "Una factura de móvil más larga que la mesa.", "Una bolletta del telefono più lunga della scrivania.", "Eine Handyrechnung, länger als der Tisch."),
    ("clue.HabitReading", "A code hidden in a library book.", "Um código escondido em um livro da biblioteca.", "Un código oculto en un libro de la biblioteca.", "Un codice nascosto in un libro della biblioteca.", "Ein Code, versteckt in einem Buch der Bücherei."),
    ("clue.HabitWhistling", "A witness heard somebody whistling.", "Uma testemunha ouviu alguém assobiando.", "Un testigo oyó a alguien silbar.", "Un testimone ha sentito qualcuno fischiettare.", "Ein Zeuge hörte jemanden pfeifen."),

    // Results.
    ("end.Completed", "Contract fulfilled", "Contrato cumprido", "Contrato cumplido", "Contratto concluso", "Auftrag erfüllt"),
    ("end.Captured", "Captured", "Capturado", "Capturado", "Catturato", "Gefasst"),
    ("end.CoverBlown", "Cover blown", "Disfarce descoberto", "Al descubierto", "Copertura saltata", "Aufgeflogen"),
    ("end.SpyEscaped", "The spy got away", "O espião escapou", "El espía escapó", "La spia è fuggita", "Der Spion ist entkommen"),
    ("end.Captured.help", "The guards show you the door, and not politely. Doors and lockers break their line of sight.", "Os guardas mostram a porta da rua, e sem gentileza. Portas e armários quebram a linha de visão.", "Los guardias te enseñan la puerta, y sin amabilidad. Las puertas y las taquillas cortan su línea de visión.", "Le guardie ti accompagnano alla porta, e non con gentilezza. Porte e armadietti interrompono la loro visuale.", "Die Wächter zeigen dir die Tür, und nicht höflich. Türen und Spinde unterbrechen ihre Sicht."),
    ("end.CoverBlown.help", "Too many innocent people were accused. Wait until the dossier leaves a single name.", "Inocentes demais foram acusados. Espere o dossiê deixar um único nome.", "Acusaste a demasiados inocentes. Espera a que el expediente deje un solo nombre.", "Troppi innocenti accusati. Aspetta che nel dossier resti un solo nome.", "Zu viele Unschuldige wurden angeklagt. Warte, bis in der Akte nur ein Name bleibt."),
    ("end.SpyEscaped.help", "The spy reached the street first. Start running as soon as the smoke clears.", "O espião chegou à rua primeiro. Corra assim que a fumaça baixar.", "El espía llegó antes a la calle. Corre en cuanto se disipe el humo.", "La spia è arrivata prima in strada. Corri appena il fumo si dirada.", "Der Spion war zuerst auf der Straße. Renn los, sobald sich der Rauch verzieht."),
    ("result.time", "Time: {0} (par {1})", "Tempo: {0} (alvo {1})", "Tiempo: {0} (objetivo {1})", "Tempo: {0} (da battere {1})", "Zeit: {0} (Ziel {1})"),
    ("result.clues", "Clues: {0}/{1}", "Pistas: {0}/{1}", "Pistas: {0}/{1}", "Indizi: {0}/{1}", "Hinweise: {0}/{1}"),
    ("result.alarms", "Alarms: {0}  ·  Wrong accusations: {1}", "Alarmes: {0}  ·  Acusações erradas: {1}", "Alarmas: {0}  ·  Acusaciones erróneas: {1}", "Allarmi: {0}  ·  Accuse sbagliate: {1}", "Alarme: {0}  ·  Falsche Anklagen: {1}"),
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
    ("quick.suspects", "Suspects", "Suspeitos", "Sospechosos", "Sospetti", "Verdächtige"),
    ("quick.suspects.help", "More suspects mean more people to observe.", "Mais suspeitos significam mais gente para observar.", "Más sospechosos, más gente que observar.", "Più sospetti significano più persone da osservare.", "Mehr Verdächtige heißt mehr Leute zu beobachten."),
    ("quick.planted", "Planted clue", "Pista plantada", "Pista falsa", "Indizio falso", "Gefälschter Hinweis"),
    ("quick.planted.help", "Adds one false clue that contradicts a true one.", "Acrescenta uma pista falsa que contradiz uma verdadeira.", "Añade una pista falsa que contradice a una verdadera.", "Aggiunge un indizio falso che ne contraddice uno vero.", "Fügt einen falschen Hinweis hinzu, der einem echten widerspricht."),
    ("quick.dark", "Lights out", "Luzes apagadas", "Luces apagadas", "Luci spente", "Licht aus"),
    ("quick.dark.help", "You only see what is near you. The guards carry flashlights.", "Você só vê o que está perto. Os guardas levam lanternas.", "Solo ves lo que tienes cerca. Los guardias llevan linternas.", "Vedi solo ciò che ti è vicino. Le guardie portano torce.", "Du siehst nur, was in der Nähe ist. Die Wächter tragen Taschenlampen."),
    ("quick.start", "Start", "Começar", "Empezar", "Inizia", "Starten"),
    ("quick.start.help", "The spy and the clues change every time.", "O espião e as pistas mudam a cada vez.", "El espía y las pistas cambian cada vez.", "La spia e gli indizi cambiano ogni volta.", "Der Spion und die Hinweise ändern sich jedes Mal."),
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
