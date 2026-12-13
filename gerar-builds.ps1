# Gera o builds.json completo a partir das builds curadas atuais + tabelas abaixo.
# Uso: powershell -ExecutionPolicy Bypass -File .\gerar-builds.ps1
# - mantem as builds curadas (renomeando Incarnon p/ item base, p/ casar com as imagens)
# - adiciona 1 build por Warframe base (+ variante Prime quando existe)
# - adiciona 1 build por arma das categorias do wiki (templates por classe/tier)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Path $MyInvocation.MyCommand.Path -Parent)

function Slug([string]$s) {
    $n = $s.Normalize([Text.NormalizationForm]::FormD)
    $sb = New-Object Text.StringBuilder
    foreach ($c in $n.ToCharArray()) {
        if ([Globalization.CharUnicodeInfo]::GetUnicodeCategory($c) -eq [Globalization.UnicodeCategory]::NonSpacingMark) { continue }
        if ($c -match '[a-z0-9]') { [void]$sb.Append($c) }
        elseif ($c -match '[A-Z]') { [void]$sb.Append($c.ToString().ToLower()) }
    }
    return $sb.ToString()
}

function WeaponGroup([string]$name) {
    $g = $name
    foreach ($p in @("Kuva ","Tenet ","Coda ","Prisma ","Sancti ","Secura ","Telos ","Vaykor ","Synoid ","Rakta ","Mara ","Dex ")) {
        if ($g.StartsWith($p)) { $g = $g.Substring($p.Length); break }
    }
    foreach ($s in @(" Prime"," Vandal"," Wraith")) {
        if ($g.EndsWith($s)) { $g = $g.Substring(0, $g.Length - $s.Length) }
    }
    if ($g.StartsWith("Mk1-")) { $g = $g.Substring(4) }
    return $g
}

function WeaponFarm([string]$name) {
    if ($name -match " Prime$") { return "Partes Prime em Relíquias (rotação atual no jogo) + Foundry." }
    if ($name -match "^Kuva ") { return "Lich Kuva: progenitora em missões Grineer, rivalidade e requiem mods." }
    if ($name -match "^Tenet ") { return "Lich Tenet no Railjack Corpus: progenitora, rivalidade e fusão de lichs p/ elemento." }
    if ($name -match "^Coda ") { return "Lich Coda (Höllvania): confrontos e recompensas da região Techrot." }
    if ($name -match " Vandal$| Wraith$") { return "Invasões e eventos (recompensa de facção); confira o Codex da arma." }
    if ($name -match "^Prisma ") { return "Baro Ki'Teer (lojista do Relay) com Ducats e Plasmas." }
    if ($name -match "^(Sancti|Secura|Telos|Vaykor|Synoid|Rakta) ") { return "Comprada com reputação do sindicato correspondente (Steel Meridian, Cephalon Suda, Arbiter, Red Veil, New Loka, Perrin)." }
    if ($name -match "^Mk1-") { return "Versão inicial: compra no Mercado / inventário inicial com créditos." }
    if ($name -match "^(Dex |Pride|Liszie|Lizzie)") { return "Evento Dex (aniversário) — confira a aba de eventos do jogo." }
    return "Blueprint no Mercado/Dojo/pesquisa conforme a arma; a tela do item no jogo mostra as fontes exatas."
}

# ---------- mods extras adicionados ao catalogo ----------
$extraMods = @(
    @{id="point_blank"; name="Point Blank"; polarity="-"; drain=9; category="Primary,Secondary"; effect="+120% de Dano (escopetas)."; farm="Lua — Apolo (Disruption) e progressão Grineer."},
    @{id="primed_point_blank"; name="Primed Point Blank"; polarity="-"; drain=8; category="Primary,Secondary"; effect="+165% de Dano (escopetas)."; farm="Baro Ki'Teer — Ducats/Platina."},
    @{id="hells_chamber"; name="Hell's Chamber"; polarity="-"; drain=9; category="Primary,Secondary"; effect="+100% de Multishot (escopetas)."; farm="Netuno — Corpus e chefes de progressão."},
    @{id="blaze"; name="Blaze"; polarity="V"; drain=9; category="Primary,Secondary"; effect="+60% de Dano e +60% Heat (escopetas)."; farm="Cofres Corrompidos Orokin — Deimos (Vaults)."},
    @{id="chilling_reload"; name="Chilling Reload"; polarity="V"; drain=9; category="Primary,Secondary"; effect="+60% Cold e +30% velocidade de recarga (escopetas)."; farm="Cofres Corrompidos Orokin — Deimos (Vaults)."},
    @{id="shell_shock"; name="Shell Shock"; polarity="V"; drain=9; category="Primary,Secondary"; effect="+60% Electric e +60% Status (escopetas)."; farm="Cofres Corrompidos Orokin — Deimos (Vaults)."},
    @{id="accelerated_blast"; name="Accelerated Blast"; polarity="-"; drain=9; category="Primary,Secondary"; effect="+90% Cadência e +90% Recarga (escopetas)."; farm="Drop de Corpus em Netuno/Europa."},
    @{id="rolling_guard"; name="Rolling Guard"; polarity="V"; drain=8; category="Warframe"; effect="Rolamento concede invulnerabilidade curta com recarga para a habilidade."; farm="Arbitrations — Vitus Essence."},
    @{id="primed_pressure_point"; name="Primed Pressure Point"; polarity="-"; drain=8; category="Melee"; effect="+165% de Dano corpo-a-corpo."; farm="Baro Ki'Teer — Ducats/Platina (Primed mods)."},
    @{id="spoiled_strike"; name="Spoiled Strike"; polarity="-"; drain=9; category="Melee"; effect="+100% de Dano, -20% velocidade de ataque."; farm="Cofres Corrompidos Orokin — Deimos (Vaults)."},
    @{id="drifting_contact"; name="Drifting Contact"; polarity="-"; drain=9; category="Melee"; effect="+40% Chance de Status e Combo dura mais."; farm="Drop de inimigos em missões Steel Path de Lua/Deimos."},
    @{id="focus_energy"; name="Focus Energy"; polarity="V"; drain=9; category="Melee"; effect="+100% Eficiência corpo-a-corpo (Heavy Attacks mais baratos)."; farm="Cofres Corrompidos Orokin — Deimos (Vaults)."}
)

# ---------- templates de Warframe por papel ----------
$roleTemplates = @{
    caster  = @{ aura="growing_power"; exilus="power_drift"; arcanes=@("arcane_energize","molt_augmented"); forma=4; stats=@(90,55,75,45); mods=@("blind_rage","transient_fortitude","augur_secrets","primed_continuity","streamline","primed_flow","constitution","vitality") }
    tank    = @{ aura="corrosive_projection"; exilus="power_drift"; arcanes=@("arcane_grace","arcane_guardian"); forma=3; stats=@(55,95,60,35); mods=@("intensify","steel_fiber","adaptation","vitality","primed_flow","streamline","constitution","rolling_guard") }
    support = @{ aura="brief_respite"; exilus="power_drift"; arcanes=@("arcane_energize","molt_efficiency"); forma=3; stats=@(45,70,95,50); mods=@("intensify","augur_message","primed_continuity","streamline","primed_flow","constitution","stretch","vitality") }
    stealth = @{ aura="corrosive_projection"; exilus="power_drift"; arcanes=@("arcane_energize","molt_efficiency"); forma=4; stats=@(78,62,72,55); mods=@("transient_fortitude","augur_secrets","primed_continuity","streamline","primed_flow","constitution","stretch","vitality") }
    speed   = @{ aura="corrosive_projection"; exilus="rush"; arcanes=@("arcane_energize","molt_efficiency"); forma=2; stats=@(42,70,90,92); mods=@("intensify","constitution","primed_continuity","streamline","vitality","steel_fiber","augur_message","adaptation") }
    summon  = @{ aura="corrosive_projection"; exilus="power_drift"; arcanes=@("arcane_energize","molt_augmented"); forma=4; stats=@(72,66,86,42); mods=@("blind_rage","transient_fortitude","augur_secrets","primed_continuity","streamline","primed_flow","constitution","vitality") }
    melee   = @{ aura="steel_charge"; exilus="power_drift"; arcanes=@("arcane_grace","arcane_fury"); forma=3; stats=@(84,82,52,45); mods=@("intensify","steel_fiber","adaptation","vitality","primed_flow","streamline","constitution","rolling_guard") }
    farmer  = @{ aura="infested_impedance"; exilus="power_drift"; arcanes=@("arcane_grace","arcane_energize"); forma=3; stats=@(35,80,70,100); mods=@("despoil","equilibrium","shield_of_shadows","vitality","primed_flow","streamline","constitution","stretch") }
}

# ---------- Warframes: Nome|Papel|Tier|Farm|Sinergia|Como usar (passos separados por " / ") ----------
$frameRows = @(
"Excalibur|melee|S|Blueprint do conselho na Terra (cap. Marte — Tenente Lech Kril/Vor) e pesquisa no Dojo.|A espada exaltada Exalted Blade escala com mods corpo-a-corpo; cega grupos com Radial Blind e ataca à distância.|1) Use Radial Blind (2) para cegar a sala. / 2) Ligue a Exalted Blade (4) e corte com ataques pesados mirando nos cegos. / 3) Slash Dash (1) reposiciona e limpa corredores.",
"Excalibur Umbra|melee|S|Missão de história The Sacrifice (Lua) — recebido pronto.|Mesma Exalted Blade com polaridades Umbra e IA própria quando você sai do corpo; casa com qualquer melee de alto dano.|1) Ligue a Exalted Blade (4) em salas densas. / 2) Radial Blind (2) abre caminho e segura inimigos. / 3) Use o Umbra como tanque autônomo enquanto usa outra arma.",
"Mag|support|A|Cap. Ceres (Sargento) no caminho de progressão.|Magnetize junta inimigos numa bolha onde seus tiros critam dentro; Polarize tira escudo/armadura.|1) Magnetize (2) no grupo denso e despeje sua arma na bolha. / 2) Polarize (3) para armor-strip e energia. / 3) Crush (4) finaliza e protege com escudo temporário.",
"Frost|support|B|Cap. Ceres (Tenente Lech Kril).|Snow Globe congela a área e protege o objetivo; Avalanche quebra armadura e congela.|1) Erga o Snow Globe (3) sobre o objetivo/defesa. / 2) Recarregue o globo batendo nele com Freeze (1) se ele rachar. / 3) Avalanche (4) limpa quem ficar dentro.",
"Volt|speed|A|Pesquisa no Laboratório Tenno do Dojo (clã inicial).|Speed acelera todo o esquadrão (cadência, recarga e corrida); Shield buffa crítico.|1) Ative Speed (2) no começo da missão. / 2) Use Shield (3) em posições fixas. / 3) Discharge (4) limpa salas em ESO. (Variante dedicada na aba Variações.)",
"Loki|stealth|B|Cap. Netuno — General Sargas Ruk.|Invisibilidade longa e Decoy distraem; ideal para Spy e execução silenciosa.|1) Decoy (1) atrai o fogo. / 2) Invisível (2), atravesse salas e finalize. / 3) Switch Teleport (3) reposiciona objetivos e aliados.",
"Rhino|tank|A|Cap. Vênus — Fossa (Jackal).|Iron Skin absorve dano baseado em armadura; Roar buffa o esquadrão todo.|1) Ligue Iron Skin (2) antes do combate. / 2) Roar (3) para o time inteiro. / 3) Stomp (4) levanta e segura a sala.",
"Nyx|support|B|Derelict/Deimos — assassinato Phorid.|Chaos espalha confusão; Absorb segura dano e explode.|1) Chaos (3) joga inimigos uns contra os outros. / 2) Mind Control (1) no pesado para virar aliado. / 3) Absorb (4) carrega e detona perto do grupo.",
"Trinity|support|A|Assassinato Phorid (Derelict/Deimos).|Energy Vampire alimenta energia do time; Blessing cura e dá redução de dano.|1) Well of Life (1)+Energy Vampire (2) no alvo para energia em área. / 2) Blessing (4) cura e liga DR antes de lutas duras. / 3) Link (3) divide o dano recebido.",
"Nova|support|S|Cap. Europa — Raptor.|Molecular Prime dobra o dano recebido pelos inimigos e explode mortos em radiação; velocidade dos projéteis sob controle.|1) Molecular Prime (4) em grupos densos. / 2) Null Star (1) orbita e protege. / 3) Wormhole (3) teletransporta o time (com alcance alto).",
"Loki Prime|stealth|B|Relíquias Prime (rotação atual).|Versão Prime do Loki: mesma invisibilidade, stats melhores e polaridades extras.|1) Decoy (1) + Invisível (2) para Spy. / 2) Finalize por trás do grupo. / 3) Switch Teleport (3) para reposicionar.",
"Ash|stealth|A|Railjack Proxima (nós Corpus) e inimigos Manic em missões Grineer.|Shuriken com augment tira armadura; Teleport executa e Smoke Bomb some.|1) Marque com Shuriken (1) até cair a armadura. / 2) Teleport (3) no alvo e ataque corpo-a-corpo. / 3) Bladestorm (4) para limpar grupos marcados.",
"Trinity Prime|support|A|Relíquias Prime (rotação atual).|Versão Prime da Trinity com mais energia e escudo.|1) Energy Vampire (2) alimenta o time. / 2) Blessing (4) cura + DR. / 3) Link (3) enquanto tanka.",
"Atlas|melee|B|Assassinato Jordas Golem (quest The Jordas Precept, Eris).|Rumblers de pedra lutam por você; Landslide escala com melee e combo.|1) Evoke os Rumblers (4). / 2) Landslide (1) repetido nos inimigos (segure p/ combo). / 3) Petrify (2) vira estátuas para farm corpo-a-corpo.",
"Ember| caster|S|Cap. Netuno — General Sargas Ruk.|Fire Blast espalha Heat e tira armadura; Inferno e Heat inherit escalam em Steel Path.|1) Fire Blast (3) aplica Heat e armor-strip. / 2) Inferno (4) repetido no grupo. / 3) Immolation (2) ligada o tempo todo para buff de Heat.",
"Equinox|summon|A|Cap. Urano — Tyl Regor (rotaciona dia/noite).|Duas formas: Day foca dano (Mend & Maim), Night foca controle e sono.|1) Night: Peaceful Provocation (3) e Rest/Rage para dormir/armor-strip. / 2) Day: Maim (4) carrega e detona. / 3) Troque de forma conforme a sala pede.",
"Frost Prime|support|B|Relíquias Prime (rotação atual).|Snow Globe Prime com mais escudo de globe.|1) Erga o globo no objetivo. / 2) Avalanche (4) para limpar/congelar. / 3) Reforce o globo com Freeze (1).",
"Mag Prime|support|A|Relíquias Prime (rotação atual).|Magnetize + Polarize armor-strip cobiçados em Steel Path.|1) Magnetize (2) e foque na bolha. / 2) Polarize (3) strip + energia. / 3) Crush (4) finaliza.",
"Nova Prime|support|S|Relíquias Prime (rotação atual).|Molecular Prime com alcance/energia Prime.|1) Molecular Prime (4) dobra dano da sala. / 2) Null Star (1) protege. / 3) Wormhole (3) reposiciona.",
"Oberon|support|B|Drop de Eximus em qualquer missão (sistemas giram).|Hallowed Ground dá cura/armadura; Renewal sustenta o time.|1) Iron Renewal ligado (3) e Smite (1) no aliado mais fraco. / 2) Hallowed Ground (2) dá armor. / 3) Reckoning (4) limpa e armor-stripa.",
"Saryn|summon|S|Cap. Sedna — Kela De Thaym.|Esporos Tóxicos + Miasma: a build clássica de nuke de status.|1) Spores (1) no pesado. / 2) Espalhe reaplicando. / 3) Miasma (4) detona a rede. (Variante Prime curada nas Variações.)",
"Zephyr|stealth|B|Pesquisa no Laboratório Tenno do Dojo.|Turbulence desvia projéteis; Tail Wind voa alto.|1) Turbulence (3) contra inimigos de tiro. / 2) Hover (passiva) em pontos altos. / 3) Tornado (4) junta inimigos p/ sua arma AoE.",
"Vauban|support|A|Missões de alerta Eximus e pesquisa no Dojo.|Bastille/Vortex prendem grupos; Photon Strike marca área e armor-stripa.|1) Vortex (4) junta tudo num ponto. / 2) Photon Strike (3) com augment quebra armadura. / 3) Teslas (1) mantêm pressão contínua.",
"Nekros|farmer|A|Lephantis no Derelict/Deimos (assassinato).|Desecrate saqueia cadáveres: mais loot, orbes e drops.|1) Desecrate (3) sempre ligado — Despoil troca custo por Vida. / 2) Equilibrium equilibra tudo. / 3) Terrify (1) amedronta e expõe. (Variante Prime curada nas Variações.)",
"Nyx Prime|support|B|Relíquias Prime (rotação atual).|Chaos Prime com mais energia.|1) Chaos (3) confunde a sala. / 2) Psi Bolts (2) armor-stripa com augment. / 3) Absorb (4) detona.",
"Valkyr|melee|S|Cap. Júpiter — Alad V.|Hysteria liga garras com Lifesteal massivo e invulnerabilidade (cuidado com a barra).|1) Ligue Hysteria (4) e entre no meio do grupo. / 2) Ataques corpo-a-corpo pesam o Lifesteal. / 3) Desligue antes de zerar a fúria ou você cai.",
"Rhino Prime|tank|A|Relíquias Prime (rotação atual).|Iron Skin Prime escala absurdamente com armadura.|1) Iron Skin (2) antes de tudo. / 2) Roar (3) para o time. / 3) Stomp (4) segura a sala.",
"Oberon Prime|support|B|Relíquias Prime (rotação atual).|Hallowed Phoenix revive 1x — seguro extra.|1) Renewal (3) ligado. / 2) Hallowed Ground (2) armor. / 3) Reckoning (4) strip.",
"Zephyr Prime|stealth|B|Relíquias Prime (rotação atual).|Turbulence Prime desvia tudo que é tiro.|1) Turbulence (3). / 2) Snipers AoE nos tornados (4). / 3) Mobilidade aérea com Tail Wind (1).",
"Volt Prime|speed|A|Relíquias Prime (rotação atual).|Duas variantes curadas: Discharge (nuke) e Speed Frame.|1) Veja as Variações desta aba. / 2) Discharge (4) em ESO ou Speed (2) em captura. / 3) Shield (3) p/ crítico do time.",
"Nekros Prime|farmer|A|Relíquias Prime (rotação atual).|Build curada de Desecrate nas Variações.|1) Desecrate (3) ligado. / 2) Despoil + Equilibrium. / 3) Fique perto dos corpos.",
"Saryn Prime|summon|S|Relíquias Prime (rotação atual).|Build curada Esporos Tóxicos nas Variações.|1) Spores (1) no pesado. / 2) Espalhe. / 3) Miasma (4) detona.",
"Loki Prime|stealth|B|Relíquias Prime (rotação atual).|Invisível Prime para Spy.|1) Decoy (1). / 2) Invisível (2). / 3) Finalize por trás."
)
$frameRows += @(
"Hydroid|support|B|Cap. Terra/Oro — Capitão Vor (drop inicial) e missões Aquáticas.|Tempest Barrage + Plunder: rouba armadura e distribui buff à equipe.|1) Plunder (3) no inimigo marcado distribui o buff. / 2) Tempest Barrage (1) cobre a área. / 3) Tentacle Swarm (4) prende o grupo na chuva.",
"Inaros|tank|A|Quest Sands of Inaros (Marte, Baro).|Sem escudo: Vida e armadura gigantes; come corpos para curar.|1) Devour (1) segura inimigos e cura. / 2) Sandstorm (2) anda e bate. / 3) Scarab Swarm (4) cobre você de armadura extra.",
"Ivara|stealth|A|Missões Spy (partes nas rotações).|Proâwler invisível com dash; lança flechas elementais na Artemis Bow.|1) Prowl (3) invisível anda devagar — agache p/ coletar bônus. / 2) Cloak Arrow (2) no objetivo. / 3) Artemis Bow (4) para combate sério.",
"Limbo|support|B|Quest The Limbo Theorem (Netuno, cadeias de bounties).|Rift separa planos: controle total de quem entra/sai do Void.|1) Banish (1) manda o alvo pro Rift. / 2) Stasis (3) congela o tempo no Rift. / 3) Cataclysm (4) cria a bolha; cuidado com aliados dentro dela.",
"Mirage|summon|A|Quest Hidden Messages + partes em Marte.|Clones de Hall of Mirrors multiplicam seu dano; Eclipse buffa ou protege conforme a luz.|1) Eclipse (2) na luz para dano. / 2) Hall of Mirrors (1) clones atiram junto. / 3) Prism Guard (4) lazer giratório.",
"Nova|support|S|Cap. Europa — Raptor.|(base já cadastrada — Molecular Prime)|1) Molecular Prime (4). / 2) Null Star (1). / 3) Wormhole (3).",
"Nidus|summon|A|Eris — quest Inaros/The Glast Gambit e Operações Infestadas.|Stacks de Mutação curam, buffam e revivem; larvas agrupam.|1) Virulence (1) em grupo stacka Mutação. / 2) Larva (2) junta tudo. / 3) Ravenous (4) no centro para Sustain. Gaste 100 stacks p/ reviver.",
"Octavia|support|S|Caches Spy na Lua (derivação Orokin) + blueprint no Dojo.|Mallete+Resonator+Metronome: música que mata e confunde — DPS infinito sem mirar.|1) Mallet (1) no chão. / 2) Resonator (2) leva os inimigos até ela. / 3) Mandachord: pule no ritmo da 4 (Amp) para buff de dano/velocidade.",
"Titania|stealth|A|Quest The Silver Grove (Terra) — partes em missões separadas.|Razorwing voa e encolhe; Dex Pixia metralha.|1) Razorwing (4) e voe. / 2) Dex Pixia com cadência alta nos pontos fracos. / 3) Lantern (2) distrai e Spellbind (1) protege.",
"Trinity|support|A|(base já cadastrada)|Energy Vampire + Blessing.|1) Vampire (2). / 2) Blessing (4). / 3) Link (3).",
"Valkyr|melee|S|Cap. Júpiter — Alad V.|(base já cadastrada — Hysteria)|1) Hysteria (4). / 2) Corpo-a-corpo. / 3) Cuidado com a barra.",
"Zephyr|stealth|B|Pesquisa no Dojo.|(base já cadastrada — Turbulence)|1) Turbulence (3). / 2) Tornados (4). / 3) Voo (1).",
"Khora|summon|S|Sanctuary Onslaught (rotação).|Venari defende/ataca; Strangledome gruda grupo; Whipclaw escala com stats.|1) Strangledome (4) no grupo. / 2) ensnare (2) puxa. / 3) Whipclaw (1) com Venari (3) no modo ataque.",
"Chroma|tank|A|Quest The New Strange + sindicatos (New Loka).|Elemento do espectro muda buffs; Vex Armor escala dano/armadura ao apanhar.|1) Escolha o elemento conforme a missão. / 2) Effigy (4) para farm de créditos. / 3) Vex Armor (3) ligado após apanhar.",
"Atlas|melee|B|(base já cadastrada — Rumblers)|Landslide + Rumblers.|1) Rumblers (4). / 2) Landslide (1). / 3) Petrify (2).",
"Wukong|melee|A|Pesquisa no Laboratório Tenno do Dojo.|Clone Defy luta ao lado e Iron Staff escala.|1) Clone (2) ligado. / 2) Iron Staff (1) corpo-a-corpo. / 3) Cloud Walker (3) atravessa e cura.",
"Nezha|speed|A|Depósitos em Eris (Cérbero/Neptuno).|Chakram ricocheteia e cura; Warding Halo protege.|1) Divine Spears (4) prende. / 2) Blazing Chakram (2) distribui furos e cura. / 3) Fire Walker (1) deixa rastro de fogo.",
"Ivara|stealth|A|(base já cadastrada — Prowl)|Artemis Bow exaltada.|1) Prowl (3). / 2) Artemis Bow (4). / 3) Cloak Arrow (2).",
"Baruuk|melee|A|Little Duck (Fortuna, Vox Solaris).|Serene Storm: punhos exaltados escalam com calma restaurada.|1) Desarm (passiva) apanhando. / 2) Restraint gerenciado com Lull (1). / 3) Desert Wind (4) punhos de dano AoE.",
"Gara|support|A|Bounties de Cetus (Plains of Eidolon).|Glass Prime stacking: Shattered Lash acumula dano no escudo de vidro.|1) Mass Vitrify (4) gera vidro. / 2) Shattered Lash quebra e stacka o dano no Splinter Storm (2). / 3) Spectrorage (3) puxa inimigos p/ o vidro.",
"Garuda|melee|S|Bounties de Orb Vallis (Fortuna).|Talons cortam com Slash; Dread Mirror/Dread Heart giram economia de sangue.|1) Dread Mirror (1) marca e drena. / 2) Bloodletting (3) troca vida por energia. / 3) Seeking Talons (4) aplica Slash + vulnerabilidade. (Variante Prime curada.)",
"Gauss|speed|S|Sedna — Kappa (Disruption).|Redline acelera tudo; Kinetic Plating reduz dano cinético.|1) Mach Rush (1) atravessa salas. / 2) Kinetic Plating (2) seguro. / 3) Redline (4) cadência e recarga insanas p/ o time.",
"Grendel|tank|A|Arbitrations (Honors) e lojas de sindicatos.|Engole inimigos; Nourish viraliza e alimenta energia.|1) Feast (1) engole o grupo. / 2) Nourish (2) viraliza e energiza. / 3) Pulverize (4) vira bola e rola por cima.",
"Harrow|support|A|Kuva Survival (defection) e missões Kuva.|Crits por abate (Knell-style), escudos por dano e energia por críticos.|1) Thurible (2) carregue e libere energia. / 2) Penance (1) sacrifica escudo por fire rate/velocidade. / 3) Condemn (1) prende e dá escudo.",
"Hildryn|tank|A|Exploiter Orb (Vallis) e pesquisa Dojo.|Sem energia: escudo vira combustível; Aegis Storm segura o céu.|1) Shield Pillage (2) tira escudo/armadura inimiga. / 2) Haven (1) link dá escudo ao aliado. / 3) Aegis Storm (4) voa e atira — cuidado com o drain.",
"Revenant|tank|S|Bounties Eidolon (Plains).|Mesmer Skin imortal; Enthrall cria aliados; Reave drena vida/escudo.|1) Mesmer Skin (2) ligado. / 2) Enthrall (1) no pesado. / 3) Reave (3) fura e cura. (Variante Prime curada.)",
"Octavia Prime|support|S|Relíquias Prime (rotação atual).|Mallete Prime com música.|1) Mallet (1). / 2) Resonator (2). / 3) Amp (4) no ritmo.",
"Atlas Prime|melee|B|Relíquias Prime (rotação atual).|Rumblers Prime.|1) Rumblers (4). / 2) Landslide (1). / 3) Petrify (2).",
"Sevagoth|summon|A|Railjack (missões Corpus) e Sister of Parvos.|Duas formas: Gloom lentidão + Shadow exaltado.|1) Gloom (3) gruda lentidão no grupo. / 2) Reap (1)+Sow (2) espalham alma. / 3) Shadow (passiva) quando cai, luta sozinho.",
"Styanax|support|A|Quest Veilbreaker (Kahl) e Yonta (Zariman).|Tharros lança escudo e tira armadura/escudo; Final Stand mira.|1) Tharros Strike (2) strip em área. / 2) Rally (3) energia ao time. / 3) Final Stand (4) chunka com irradiação.",
"Lavos|support|A|Bounties/Vaults de Deimos (Necralisk).|Sem energia: transmuta elementos a cada habilidade.|1) Transmute (3) define o elemento. / 2) Vial Rush (2) congela e espalha estado. / 3) Catalyze (4) detona tudo que foi transmutado.",
"Caliban|summon|B|Narmer Bounties (Veilbreaker) e lojas.|Razor Gyre gira; Proveniência invoca Sentients.|1) Razor Gyre (2) gira e corta. / 2) Fusion Strike (1) armor-stripa com augment. / 3) Summon (3) Sentients lutam por você.",
"Voruna|melee|A|Conjunction Survival (Lua, Zariman).|Passivas à escolha; Ulfruns Descent salta entre alvos.|1) Escolha a passiva conforme a missão. / 2) Shroud of Dynar (2) invisível crítico. / 3) Ulfruns (4) salta grupo a grupo.",
"Gyre|caster|A|Zariman (bounties Holdfasts).|Rotorswells eletrificam críticos em cadeia.|1) Rotorswell (3) nos críticos. / 2) Cathode current (2) acelera. / 3) Coil Horizon (4) junta e eletrocuta.",
"Xaku|caster|A|Bounties Arcana (Deimos).|Armas vazias com void damage e armor-strip automático do 2.|1) Xata's Whisper (2) armor-strip + void. / 2) Grasp of Lohk (1) rouba armas. / 3) The Lost (3) + Void Dash (4) imortal.",
"Yareli|support|B|Quest Waverider (Fortuna).|Merulina surfa e protege; aquablades cortam.|1) Merulina (3) montaria com proteção. / 2) Aquablades (1) cortam ao redor. / 3) Riptide (4) puxa grupo p/ dentro.",
"Citrine|support|A|Tycho — Lua (Disruption).|Preservação cura e dá status; prismas perfuram.|1) Fractured Blast (1) strip + dano. / 2) Preserving Shell (2) status + cura ao time. / 3) Prismatic Gem (4) marca pontos fracos.",
"Dagath|stealth|A|Abyssal Beacons (Ceres/Deimos) e Dojo.|Doom marca críticos; cavalo Spectral caça.|1) Doom (1) marca o alvo. / 2) Wyrd Sylles (3) lembra os marcados e ataca. / 3) Grave Spirit (2) invisível critando.",
"Dante|support|S|Quest Dante Unbound (Whispers in the Walls).|Verses montam Overguard e buffs; Noctua grimório exaltado.|1) Light Verse dá Overguard. / 2) Dark Verse armor-stripa. / 3) Noctua (4) limpa salas. (Variante Prime curada.)",
"Qorvex|tank|B|Zariman — Meltdown (Disruption).|Chiroptolyst atira radiação; Crucible of Radiation irradia a área.|1) Containment Wall (2) trava corredores. / 3) Crucible (4) dano contínuo. / 2) Chiroptolyst (1) dano de radiação em linha.",
"Jade|support|A|Ascensão (eventos/Operações).|Glory on High voa e atira; buffs de grupo.|1) Ophelim Eyes (2) marca e enfraquece. / 2) Soundprest (3) buff. / 3) Glory on High (4) metralha voando.",
"Koumei|support|B|Shrine Defense (Earth, atualizações).|Dados rolam a cada decretação — buffs aleatórios e dano.|1) Kumihimo (1) rola o dado. / 2) Bunraku (3) marca área. / 3) Omamori (2) amuletos protegem contra dano fatal.",
"Kullervo|melee|S|Duviri — Kullervo's Hold (missão especial).|Recomendações de combo: Wrathful Advance teleporte crítico; Collective Curse espalha dano.|1) Collective Curse (2) marca o grupo. / 2) Teleporte (1) no marcado e corte. / 3) Storm of Ukko (4) cadeia de relâmpagos.",
"Cyte-09|stealth|A|Quest Hex (1999) e Operações da Höllvania.|Sniper invisível; Neutralizer visa grupos.|1) Seek (1) marca pontos fracos. / 2) Evacuate (2) invisível e recarrega. / 3) Neutralizer (4) sniper de área.",
"Temple|summon|B|Arcade da Höllvania (Techrot Encore, 1999).|Exalted flamejante: Riffs de guitarra que queimam salas.|1) Exalted (4) assume a forma flamejante. / 2) Riffs (1-3) queimam à distância. / 3) Mantenha distância de grupos resistentes.",
"Oraxia|stealth|B|Operações da Höllvania / missões Techrot (2025).|Aranha que escala paredes e teias.|1) Teias (1/2) imobilizam e marcam. / 2) Escalada passiva por corredores. / 3) Veneno contínuo nos marcados.",
"Uriel|melee|B|Atualização 2026 — confira o Codex.|Punhos/Guarda demoníaca de fogo (flavor 2026).|1) Avance com habilidades de fogo. / 2) Corpo-a-corpo pesado. / 3) Confira as notas da atualização dela no Codex.",
"Nokko|support|B|Atualização 2026 — confira o Codex.|Frame cogumelo de suporte (flavor 2026).|1) Espore suporte ao time. / 2) Controle de área. / 3) Confira as notas da atualização no Codex.",
"Follie|caster|B|Atualização 2026 — confira o Codex.|Frame teatral/geométrico (flavor 2026).|1) Controle de área geométrico. / 2) Danos em sequência. / 3) Confira as notas da atualização no Codex.",
"Narin|support|B|Atualização 2026 — confira o Codex.|Frame de suporte (flavor 2026).|1) Buffs ao esquadrão. / 2) Controle de área. / 3) Confira as notas da atualização no Codex.",
"Brysko|stealth|B|Atualização 2026 — confira o Codex.|Frame furtivo (flavor 2026).|1) Invisibilidade e execução. / 2) Danos à distância. / 3) Confira as notas da atualização no Codex.",
"Sirius & Orion|summon|B|Atualização 2026 — confira o Codex.|Frame duplo (dois guerreiros num corpo).|1) Alterne formas conforme a sala. / 2) Combine alcance e corpo-a-corpo. / 3) Confira as notas da atualização no Codex.",
"Stalker|melee|B|Operações/Acolytes e versões jogáveis recentes.|Jackal de guerra: Dread e Hate na mão.|1) Smoke (invisível). / 2) Life Steal por abates. / 3) Execute alvos isolados. Confira a versão jogável atual no Codex.",
"Grendel|tank|A|(base já cadastrada)|Nourish viraliza.|1) Feast (1). / 2) Nourish (2). / 3) Pulverize (4).",
"Wisp Prime|support|S|Relíquias Prime (rotação atual).|Reservatórios Prime: vida, velocidade e fogo em estações.|1) Coloque os 3 reservatórios (1-3). / 2) Wil-o-Wisp (2) distrai. / 3) Sol Gate (4) raio contínuo."
)
$frameRows += @(
"Banshee|stealth|B|Cap. Ceres — Tenente Lech Kril (chassis) e ondas Corpus.|Silence apaga sentidos; Sonar marca pontos fracos e Savage compensa.|1) Sonar (2) nos inimigos p/ ponto fraco. / 2) Silence (3) e finalize de longe. / 3) Sonic Boom (1) empurra quem encostar.",
"Mesa|summon|S|Assassinato em ODD (mutalítico) — chaves de invasão.|Peacemaker com Regulators (build dedicada).|1) Monte energia. / 2) Peacemaker (4) em corredor. / 3) Shooting Gallery (2) reduz dano do time. (Variante Prime curada.)",
"Protea|support|S|Granum Void (coroas, Fortuna).|Dispensa fornece munição/energia/vida; Temporal Anchor volta no tempo.|1) Dispensary (3) no chão p/ time. / 2) Larva (1) agrupa. / 3) Temporal Anchor (4) como seguro: ative antes de lutar e deixe estourar.",
"Wisp|support|S|Ropalolysta em Júpiter (Lua).|Reservatórios de vida/velocidade/fogo buffam todo o time.|1) Monte os 3 reservatórios (1-3) no caminho. / 2) Wil-o-Wisp (2) distrai. / 3) Sol Gate (4) raio. (Variante Prime adicionada.)"
)

# Warframes que já têm variante Prime (wiki, dez/2026)
$primeFrames = @("Ash","Atlas","Banshee","Baruuk","Caliban","Chroma","Citrine","Ember","Equinox","Excalibur","Frost","Gara","Garuda","Gauss","Grendel","Gyre","Harrow","Hildryn","Hydroid","Inaros","Ivara","Khora","Kullervo","Lavos","Limbo","Loki","Mag","Mesa","Mirage","Nekros","Nezha","Nidus","Nova","Nyx","Oberon","Octavia","Protea","Revenant","Rhino","Saryn","Sevagoth","Styanax","Titania","Trinity","Valkyr","Vauban","Volt","Voruna","Wisp","Wukong","Xaku","Yareli","Zephyr")

# ---------- Armas (categorias do wiki, dez/2026) ----------
$primaryList = "Acceltra|Acceltra Prime|Aeolak|Afentis|Afentis Prime|Alternox|Alternox Prime|Ambassador|Amprex|Arca Plasmor|Argonak|Artemis Bow (Weapon)|Astilla|Astilla Prime|Attica|AX-52|Basmu|Battacor|Baza|Baza Prime|Boar|Boar Prime|Boltor|Boltor Prime|Braton|Braton Prime|Braton Vandal|Bubonico|Burston|Burston Prime|Buzlok|Carmine Penta|Catchmoon|Cedo|Cedo Prime|Cernos|Cernos Prime|Cinta|Coda Bassocyst|Coda Bubonico|Coda Hema|Coda Sporothrix|Coda Synapse|Convectrix|Corinth|Corinth Prime|Daikyu|Daikyu Prime|Dera|Dera Vandal|Dex Sybaris|Drakgoon|Dread|EFV-5 Jupiter|Enkaus|Evensong|Exergis|Felarx|Ferrox|Flux Rifle|Fulmin|Fulmin Prime|Gaze|Glaxion|Glaxion Vandal|Gorgon|Gorgon Wraith|Gotva Prime|Grakata|Grinlok|Haalvu|Harpak|Hek|Hema|Higasa|Hind|Ignis|Ignis Wraith|Javlok|Karak|Karak Wraith|Kohm|Komorex|Kuva Bramma|Kuva Chakkhurr|Kuva Drakgoon|Kuva Hek|Kuva Hind|Kuva Karak|Kuva Kohm|Kuva Ogris|Kuva Quartakk|Kuva Sobek|Kuva Tonkor|Kuva Zarr|Lanka|Latron|Latron Prime|Latron Wraith|Lenz|Lizzie|Miter|Mk1-Braton|Mk1-Paris|Mk1-Strun|Mutalist Cernos|Mutalist Quanta|Nagantaka|Nagantaka Prime|Nataruk|Neutralizer|Nunchasa|Ogris|Opticor|Opticor Vandal|Panthera|Panthera Prime|Paracyst|Paris|Paris Prime|Penta|Perigale|Perigale Prime|Phage|Phantasma|Phantasma Prime|Phenmor|Prisma Gorgon|Prisma Grakata|Prisma Grinlok|Prisma Lenz|Prisma Tetra|Proboscis Cernos|Purgator 1|Quanta|Quanta Vandal|Quartakk|Quellor|Rakta Cernos|Rattleguts|Rauta|Rauta Prime|Reconifex|Rubico|Rubico Prime|Sancti Tigris|Scourge|Scourge Prime|Secura Penta|Shedu|Simulor|Snipetron|Snipetron Vandal|Sobek|Soma|Soma Prime|Sporelacer|Sporothrix|Stahlta|Steflos|Steflos Prime|Stradavar|Stradavar Prime|Strun|Strun Prime|Strun Wraith|Supra|Supra Vandal|Sybaris|Sybaris Prime|Synapse|Synoid Simulor|Telos Boltor|Tenet Arca Plasmor|Tenet Envoy|Tenet Ferrox|Tenet Flux Rifle|Tenet Glaxion|Tenet Quanta|Tenet Tetra|Tenora|Tenora Prime|Tetra|Thermian RPG|Thornbak|Tiberon|Tiberon Prime|Tigris|Tigris Prime|Tombfinger|Tonkor|Torid|Trumna|Trumna Prime|Vadarya Prime|Vaykor Hek|Vectis|Vectis Prime|Veldt|Vermisplicer|Vinquibus|Vondar|Vulkar|Vulkar Wraith|Zarr|Zenith|Zhuge|Zhuge Prime" -split "\|"

$secondaryList = "Acrid|Aegrit|Afuris|Afuris Prime|Akarius|Akarius Prime|Akbolto|Akbolto Prime|Akbronco|Akbronco Prime|Akjagara|Akjagara Prime|Aklato|Aklex|Aklex Prime|Akmagnus|Akmagnus Prime|Aksomati|Aksomati Prime|Aksondol|Akstiletto|Akstiletto Prime|Akvasto|Akvasto Prime|Akzani|Angstrum|Arca Scisco|Athodai|Athodai Prime|Atomos|Azima|Balefire Charger|Ballistica|Ballistica Prime|Bolto|Brakk|Bronco|Bronco Prime|Cantare|Castanas|Catabolyst|Catchmoon|Cestra|Coda Catabolyst|Coda Pox|Coda Tysis|Cyanex|Cycron|Despair|Detron|Dex Furis|Dex Pixia|Dual Cestra|Dual Coda Torxica|Dual Toxocyst|EFV-8 Mars|Embolist|Epitaph|Epitaph Prime|Euphona Prime|Furis|Fusilai|Gammacor|Gaze|Glory|Grimoire|Hikou|Hikou Prime|Hystrix|Hystrix Prime|Knell|Knell Prime|Kohmak|Kompressa|Kompressa Prime|Kraken|Kulstar|Kunai|Kuva Brakk|Kuva Kraken|Kuva Nukor|Kuva Seer|Kuva Twin Stubbas|Laetum|Lato|Lato Prime|Lato Vandal|Lex|Lex Prime|Magnus|Magnus Prime|Mara Detron|Marelok|Mk1-Furis|Mk1-Kunai|Noctua (Weapon)|Nukor|Ocucor|Onos|Pandero|Pandero Prime|Plinx|Pox|Prisma Angstrum|Prisma Twin Gremlins|Pyrana|Pyrana Prime|Quatz|Rakta Ballistica|Rattleguts|Regulators|Riot-848|Sagek Prime|Sancti Castanas|Scyotid|Secura Dual Cestra|Seer|Sepulcrum|Shotgun Sidearm|Sicarus|Sicarus Prime|Sonicor|Spectra|Spectra Vandal|Spira|Spira Prime|Sporelacer|Staticor|Stubba|Stug|Synoid Gammacor|Talons|Telos Akbolto|Tenet Cycron|Tenet Detron|Tenet Diplos|Tenet Plinx|Tenet Spirex|Tombfinger|Twin Grakatas|Twin Gremlins|Twin Kohmak|Twin Rogga|Twin Vipers|Twin Vipers Wraith|Tysis|Vasto|Vasto Prime|Vaykor Marelok|Velox|Velox Prime|Vermisplicer|Vesper 77|Viper|Viper Wraith|Zakti|Zakti Prime|Zylok|Zylok Prime|Zymos" -split "\|"

$meleeList = "Ack & Brunt|Amanata|Amphis|Anku|Ankyros|Ankyros Prime|Arca Titron|Arcata|Argo & Vel|Arum Spinosa|Atterax|Azothane|Balla|Bo|Bo Prime|Boltace|Broken Scepter|Broken War|Cadus|Cassowar|Caustacyst|Ceramic Dagger|Cerata|Ceti Lacera|Cobra & Crane|Cobra & Crane Prime|Coda Caustacyst|Coda Hirudo|Coda Mire|Coda Motovore|Coda Pathocyst|Corufell|Corufell Prime|Cronus|Cyath|Dabormu|Dakra Prime|Dark Dagger|Dark Split-Sword|Dark Sword|Dehtat|Desert Wind|Destreza|Destreza Prime|Dex Dakra|Dex Nikana|Diwata|Dokrahm|Dorrclave|Dragon Nikana|Dual Cleavers|Dual Ether|Dual Heat Swords|Dual Ichor|Dual Kamas|Dual Kamas Prime|Dual Keres|Dual Keres Prime|Dual Raza|Dual Skana|Dual Viciss|Dual Zoren|Dual Zoren Prime|Edun|Ekhein|Endura|Ether Daggers|Ether Reaper|Ether Sword|Exalted Blade (Weapon)|Falcor|Fang|Fang Prime|Fragor|Fragor Prime|Furax|Furax Wraith|Galariak Prime|Galatine|Galatine Prime|Galvacord|Garuda Prime Talons|Garuda Talons|Gazal Machete|Ghoulsaw|Glaive|Glaive Prime|Gram|Gram Prime|Guandao|Guandao Prime|Gunsen|Gunsen Prime|Halikar|Halikar Wraith|Harmony|Hate|Heat Dagger|Heat Sword|Heliocor|Hespar|Hirudo|Innodem|Iron Staff|Jat Kittag|Jat Kusar|Jaw Sword|Kama|Karyst|Karyst Prime|Keratinos|Kesheg|Kestrel|Kestrel Prime|Kogake|Kogake Prime|Korrudo|Korumm|Kreska|Krohkur|Kronen|Kronen Prime|Kronsh|Kuva Ghoulsaw|Kuva Shildeg|Lacera|Landslide Fists|Lecta|Lesion|Machete|Machete Wraith|Magistar|Masseter|Masseter Prime|Mewan|Mios|Mire|Mk1-Bo|Mk1-Furax|Nami Skyla|Nami Skyla Prime|Nami Solo|Nepheri|Nikana|Nikana Prime|Ninkondi|Ninkondi Prime|Obex|Ohma|Okina|Okina Prime|Ooltha|Orthos|Orthos Prime|Orvius|Pangolin Prime|Pangolin Sword|Paracesis|Pathocyst|Pennant|Plague Keewar|Plague Kripath|Plasma Sword|Praedos|Pride|Prisma Dual Cleavers|Prisma Machete|Prisma Obex|Prisma Ohma|Prisma Skana|Prova|Prova Vandal|Pulmonars|Pupacyst|Quassus|Quassus Prime|Rabvee|Rain & Shine|Rakta Dark Dagger|Reaper Prime|Redeemer|Redeemer Prime|Ripkas|Rumblejack|Ruvox|Sampotes|Sancti Magistar|Sarofang|Sarofang Prime|Sarpa|Scindo|Scindo Prime|Scoliac|Secura Lecta|Sepfahn|Serro|Shaku|Shattered Lash (Weapon)|Sheev|Sibear|Sigma & Octantis|Silva & Aegis|Silva & Aegis Prime|Skana|Skana Prime|Skiajati|Slaytra|Spinnerex|Stropha|Sun & Moon|Syam|Sydon|Synoid Heliocor|Tak & Lug|Tatsu|Tatsu Prime|Tekko|Tekko Prime|Telos Boltace|Tenet Agendus|Tenet Exec|Tenet Grigori|Tenet Livia|Thalys|Tipedo|Tipedo Prime|Tonbo|Tonkkatt|Twin Basolk|Twin Krohkur|Valkyr Talons|Vastilok|Vaykor Sydon|Venato|Venato Prime|Venka|Venka Prime|Verdilac|Vericres|Vinquibus|Vitrica|Vitrica Prime|Volnus|Volnus Prime|War|War Prime|Whipclaw (Weapon)|Wolf Sledge|Wrath|Xoris|Zenistar" -split "\|"
$tierS = @{
    Primary = @("Nataruk","Boltor Prime","Phenmor","Felarx","Kuva Zarr","Kuva Bramma","Tenet Arca Plasmor","Torid","Burston Prime","Acceltra Prime","Trumna Prime","Phantasma Prime","Cedo Prime","Gotva Prime","Boar Prime","Latron Prime","Strun Prime","Fulmin Prime","Corinth Prime","Steflos Prime")
    Secondary = @("Laetum","Kuva Nukor","Tenet Cycron","Dual Toxocyst","Epitaph Prime","Pyrana Prime","Ocucor","Onos","Catabolyst","Tenet Diplos","Lex Prime","Magnus Prime","Aksomati Prime","Akarius Prime")
    Melee = @("Dual Ichor","Hate","Praedos","Harmony","Sibear","Xoris","Glaive Prime","Kronen Prime","Nikana Prime","Gram Prime","Redeemer Prime","Vastilok","Corufell Prime","Arum Spinosa","Stropha","Ceramic Dagger","Dual Keres Prime")
}
$tierA = @{
    Primary = @("Soma Prime","Tiberon Prime","Baza Prime","Convectrix","Amprex","Arca Plasmor","Astilla Prime","Bubonico","Cernos Prime","Dread","Exergis","Ignis Wraith","Kohm","Kuva Kohm","Kuva Sobek","Kuva Ogris","Kuva Tonkor","Lanka","Lenz","Opticor Vandal","Panthera Prime","Paris Prime","Phage","Prisma Grakata","Rubico Prime","Scourge Prime","Sobek","Sporothrix","Supra Vandal","Sybaris Prime","Synapse","Tenet Flux Rifle","Tenet Glaxion","Tenet Quanta","Tigris Prime","Tonkor","Torid","Trumna","Vaykor Hek","Vectis Prime","Zhuge Prime","Zarr","Dera Vandal","Strun Wraith","Boar Prime","Hek","Kuva Hek","Kuva Karak","Kuva Quartakk","Perigale Prime","Aeolak","Afentis Prime","Basmu","Battacor","Cinta","Daikyu Prime","Dex Sybaris","Embolist","Flux Rifle","Gorgon Wraith","Harpak","Javlok","Nagantaka Prime","Paracyst","Quanta Vandal","Quellor","Rakta Cernos","Reconifex","Shedu","Simulor","Snipetron Vandal","Stahlta","Stradavar Prime","Tenet Envoy","Tenet Ferrox","Tenet Tetra","Tenora Prime","Tetra","Vadarya Prime","Vulkar Wraith","Zenith","Supra","Glaxion Vandal","Karaks","Karak Wraith","Latron Wraith","Mutalist Quanta","Opticor")
    Secondary = @("Akjagara Prime","Aklex Prime","Akstiletto Prime","Angstrum","Atomos","Azima","Ballistica Prime","Brakk","Cyanex","Despair","Dex Pixia","Dual Cestra","Euphona Prime","Furis","Gammacor","Hikou Prime","Hystrix Prime","Knell Prime","Kompressa Prime","Kraken","Kuva Brakk","Kuva Kraken","KuVa Twin Stubbas","Kuva Twin Stubbas","Magnus Prime","Mara Detron","Pandero Prime","Prisma Angstrum","Prisma Twin Gremlins","Quatz","Rakta Ballistica","Secura Dual Cestra","Sicarus Prime","Sonicor","Spectra Vandal","Twin Grakatas","Twin Vipers Wraith","Vasato Prime","Vasto Prime","Vaykor Marelok","Velox Prime","Viper Wraith","Zakti Prime","Acrid","Afuris Prime","Akbolto Prime","Akbronco Prime","Akmagnus Prime","Aksondol","Akvasto Prime","Athodai Prime","Balefire Charger","Bolto","Bronco Prime","Cestra","Dual Coda Torxica","Embolist","Fusilai","Glory","Grimoire","Kohmak","Kulstar","Lato Prime","Lato Vandal","Noctua (Weapon)","Nukor","Plinx","Pox","Regulators","Riot-848","Sagek Prime","Scyotid","Seer","Sepulcrum","Staticor","Stubba","Synoid Gammacor","Telos Akbolto","Tenet Detron","Tenet Plinx","Tenet Spirex","Twin Kohmak","Twin Rogga","Twin Vipers","Viper","Zylok Prime","Zymos","Catabolyst","Coda Catabolyst","Coda Pox","Coda Tysis","EFV-8 Mars","Spira Prime","Magnus")
    Melee = @("Atterax","Broken War","Dragon Nikana","Fragor Prime","Galatine Prime","Guandao Prime","Hirudo","Jat Kusar","Karyst Prime","Kestrel Prime","Korrudo","Kronen","Lesion","Mios","Nikana Prime","Orthos Prime","Paracesis","Pennant","Prisma Skana","Quassus Prime","Scindo Prime","Skiajati","Syam","Tatsu Prime","Tekko Prime","Tipedo Prime","Venato Prime","Vitrica Prime","Volnus Prime","War Prime","Wolf Sledge","Zenistar","Arca Titron","Banshee","Broken Scepter","Cadus","Cerata","Chakra","Cobra & Crane Prime","Corufell","Dakra Prime","Dex Nikana","Dual Ether","Enoth","Ether Sword","Fang Prime","Galvacord","Ghoulsaw","Gunsen Prime","Halikar Wraith","Heat Sword","Hespar","Innodem","Jat Kittag","Kama","Keratinos","Kesheg","Kogake Prime","Krohkur","Lacera","Masseter Prime","Nami Skyla Prime","Ninkondi Prime","Okina Prime","Pangolin Prime","Pride","Quassus","Redeemer","Sampotes","Sarofang Prime","Sigma & Octantis","Silva & Aegis Prime","Slaytra","Sydon","Tenet Agendus","Tenet Exec","Tenet Grigori","Tenet Livia","Trumna","Twin Basolk","Twin Krohkur","Vaykor Sydon","Venka Prime","Verdilac","Vericres","Vinquibus","Vulnus","Wolf Sledge","Wrath","Destreza Prime","Dex Dakra","Dual Cleavers","Dual Heat Swords","Dual Kamas Prime","Dual Raza","Dual Skana","Dual Zoren Prime","Falcor","Furax Wraith","Glaive","Gunsen","Halikar","Heat Dagger","Helios","Jaw Sword","Kama Prime","Kestrel","Kogake","Korumm","Landslide Fists","Lecta","Machete Wraith","Mire","Nami Solo","Nepheri","Nikana","Obex","Ohma","Prisma Dual Cleavers","Prisma Machete","Prisma Obex","Prova Vandal","Pulmonars","Pupacyst","Rabvee","Rain & Shine","Reaper Prime","Ripkas","Rumblejack","Ruvox","Sancti Magistar","Sarpa","Scindo","Scoliac","Secura Lecta","Sheev","Shaku","Silva & Aegis","Skana Prime","Spinnerex","Sun & Moon","Synoid Heliocor","Tak & Lug","Tatsu","Telos Boltace","Tenet Agendus","Thalys","Tonbo","Tonkkatt","Vastilok","Venka","War","Xoris","Zenistar","Ack & Brunt","Amphis","Anku","Ankyros Prime","Argo & Vel","Arum Spinosa","Atterax","Azothane","Bo Prime","Boltace","Ceramic Dagger","Cobra & Crane","Cronus","Dabormu","Dark Dagger","Dark Split-Sword","Dark Sword","Desert Wind","Destreza","Diwata","Dokrahm","Dorrclave","Dual Cleavers","Dual Ether","Dual Heat Swords","Dual Kamas","Dual Keres","Dual Skana","Dual Viciss","Dual Zoren","Edun","Ekhein","Endura","Ether Daggers","Ether Reaper","Exalted Blade (Weapon)","Fang","Fragor","Furax","Galatine","Garuda Talons","Gazal Machete","Gram","Guandao","Hate","Heliocor","Iron Staff","Karyst","Kronen","Kuva Ghoulsaw","Kuva Shildeg","Machete","Magistar","Masseter","Mewan","Mk1-Bo","Mk1-Furax","Nami Skyla","Ninkondi","Ooltha","Orthos","Pangolin Sword","Plague Keewar","Plague Kripath","Plasma Sword","Praedos","Prova","Quassus Prime","Rakta Dark Dagger","Shattered Lash (Weapon)","Sibear","Skana","Stropha","Syam","Sydon","Tekko","Tipedo","Tonbo","Valkyr Talons","Venato","Whipclaw (Weapon)","Xoris")
}
# listas A enxutas (sobrescrevem as definições amplas acima)
$tierA.Secondary = @("Akjagara Prime","Aklex Prime","Akstiletto Prime","Angstrum","Atomos","Azima","Ballistica Prime","Brakk","Cyanex","Despair","Dex Pixia","Dual Cestra","Euphona Prime","Furis","Gammacor","Hikou Prime","Hystrix Prime","Knell Prime","Kompressa Prime","Kraken","Kuva Brakk","Kuva Kraken","Mara Detron","Pandero Prime","Prisma Angstrum","Prisma Twin Gremlins","Quatz","Rakta Ballistica","Secura Dual Cestra","Sicarus Prime","Sonicor","Spectra Vandal","Twin Grakatas","Twin Vipers Wraith","Vasto Prime","Vaykor Marelok","Velox Prime","Viper Wraith","Zakti Prime","Nukor","Regulators","Tenet Detron","Tenet Plinx","Tenet Spirex","Twin Kohmak","Twin Rogga","Tysis","Epitaph","Magnus","Akarius","Kuva Twin Stubbas","Spira Prime","Synoid Gammacor","Telos Akbolto","Zylok Prime","Acrid")
$tierA.Melee = @("Atterax","Broken War","Dragon Nikana","Fragor Prime","Galatine Prime","Guandao Prime","Hirudo","Jat Kusar","Karyst Prime","Kestrel Prime","Korrudo","Lesion","Mios","Orthos Prime","Paracesis","Pennant","Prisma Skana","Quassus Prime","Scindo Prime","Skiajati","Syam","Tatsu Prime","Tekko Prime","Tipedo Prime","Venato Prime","Vitrica Prime","Volnus Prime","War Prime","Wolf Sledge","Zenistar","Arca Titron","Cobra & Crane Prime","Destreza Prime","Dex Nikana","Dual Ether","Ether Sword","Fang Prime","Galvacord","Glaive","Gunsen Prime","Halikar Wraith","Heat Sword","Hespar","Innodem","Jat Kittag","Kama","Keratinos","Kesheg","Kogake Prime","Krohkur","Kronen","Lacera","Masseter Prime","Nami Skyla Prime","Ninkondi Prime","Okina Prime","Pangolin Prime","Pride","Redeemer","Sampotes","Sarofang Prime","Sigma & Octantis","Silva & Aegis Prime","Slaytra","Sydon","Tenet Agendus","Tenet Exec","Tenet Grigori","Tenet Livia","Twin Basolk","Twin Krohkur","Venka Prime","Verdilac","Vericres","Vinquibus","Dual Cleavers","Dual Heat Swords","Dual Kamas Prime","Dual Skana","Ether Daggers","Falcor","Furax Wraith","Gram","Heat Dagger","Jaw Sword","Scoliac","Shattered Lash (Weapon)","Diwata","Exalted Blade (Weapon)","Garuda Talons","Iron Staff","Pulmonars","Desert Wind","Whipclaw (Weapon)","Amphis","Ankyros Prime","Argo & Vel","Boltace","Cadus","Caustacyst","Cerata","Ceti Lacera","Coda Caustacyst","Coda Hirudo","Coda Mire","Coda Motovore","Coda Pathocyst","Corufell","Cronus","Dakra Prime","Dark Sword","Dorrclave","Dual Keres","Dual Raza","Dual Viciss","Dual Zoren Prime","Endura","Ether Reaper","Galatine","Gazal Machete","Ghoulsaw","Guandao","Gunsen","Harmony","Hate","Heliocor","Kama","Kestrel","Kogake","Korumm","Kuva Ghoulsaw","Kuva Shildeg","Lecta","Machete Wraith","Magistar","Maw","Mewan","Mire","Nami Solo","Nepheri","Nikana","Ninkondi","Obex","Ohma","Okina","Orvius","Pangolin Sword","Pathocyst","Plague Keewar","Plasma Sword","Prisma Dual Cleavers","Prisma Machete","Prisma Obex","Prova Vandal","Pupacyst","Quassus","Rabvee","Rain & Shine","Rakta Dark Dagger","Reaper Prime","Ripkas","Rumblejack","Ruvox","Sancti Magistar","Sarpa","Scindo","Shaun","Sheev","Shaku","Silva & Aegis","Skana","Skana Prime","Spinnerex","Stropha","Sun & Moon","Synoid Heliocor","Tak & Lug","Tatsu","Tekko","Telos Boltace","Thalys","Tipedo","Tonbo","Tonkkatt","Vaykor Sydon","Venato","Venka","War","Xoris","Zenistar","Ack & Brunt","Amanata","Anku","Arca Titron","Arcata","Arum Spinosa","Azothane","Balla","Bo","Bo Prime","Broken Scepter","Cassowar","Ceramic Dagger","Cobra & Crane","Cyath","Dabormu","Dark Split-Sword","Dehtat","Destreza","Dex Dakra","Dokrahm","Dragon Nikana","Dual Cleavers","Dual Ether","Dual Heat Swords","Dual Ichor","Dual Kamas","Dual Keres","Dual Raza","Dual Skana","Dual Viciss","Dual Zoren","Edun","Ekhein","Endura","Ether Daggers","Ether Reaper","Ether Sword","Exalted Blade (Weapon)","Falcor","Fang","Fang Prime","Fragor","Fragor Prime","Furax","Furax Wraith","Galariak Prime","Galatine","Galatine Prime","Galvacord","Garuda Prime Talons","Garuda Talons","Gazal Machete","Ghoulsaw","Glaive","Glaive Prime","Gram","Gram Prime","Guandao","Guandao Prime","Gunsen","Gunsen Prime","Halikar","Halikar Wraith","Harmony","Hate","Heat Dagger","Heat Sword","Heliocor","Hespar","Hirudo","Innodem","Iron Staff","Jat Kittag","Jat Kusar","Jaw Sword","Kama","Karyst","Karyst Prime","Keratinos","Kesheg","Kestrel","Kestrel Prime","Kogake","Kogake Prime","Korrudo","Korumm","Kreska","Krohkur","Kronen","Kronen Prime","Kronsh","Kuva Ghoulsaw","Kuva Shildeg","Lacera","Landslide Fists","Lecta","Lesion","Machete","Machete Wraith","Magistar","Masseter","Masseter Prime","Mewan","Mios","Mire","Mk1-Bo","Mk1-Furax","Nami Skyla","Nami Skyla Prime","Nami Solo","Nepheri","Nikana","Nikana Prime","Ninkondi","Ninkondi Prime","Obex","Ohma","Okina","Okina Prime","Ooltha","Orthos","Orthos Prime","Orvius","Pangolin Prime","Pangolin Sword","Paracesis","Pathocyst","Pennant","Plague Keewar","Plague Kripath","Plasma Sword","Praedos","Pride","Prisma Dual Cleavers","Prisma Machete","Prisma Obex","Prisma Ohma","Prisma Skana","Prova","Prova Vandal","Pulmonars","Pupacyst","Quassus","Quassus Prime","Rabvee","Rain & Shine","Rakta Dark Dagger","Reaper Prime","Redeemer","Redeemer Prime","Ripkas","Rumblejack","Ruvox","Sampotes","Sancti Magistar","Sarofang","Sarofang Prime","Sarpa","Scindo","Scindo Prime","Scoliac","Secura Lecta","Sepfahn","Serro","Shaku","Shattered Lash (Weapon)","Sheev","Sibear","Sigma & Octantis","Silva & Aegis","Silva & Aegis Prime","Skana","Skana Prime","Skiajati","Slaytra","Spinnerex","Stropha","Sun & Moon","Syam","Sydon","Synoid Heliocor","Tak & Lug","Tatsu","Tatsu Prime","Tekko","Tekko Prime","Telos Boltace","Tenet Agendus","Tenet Exec","Tenet Grigori","Tenet Livia","Thalys","Tipedo","Tipedo Prime","Tonbo","Tonkkatt","Twin Basolk","Twin Krohkur","Valkyr Talons","Vastilok","Vaykor Sydon","Venato","Venato Prime","Venka","Venka Prime","Verdilac","Vericres","Vinquibus","Vitrica","Vitrica Prime","Volnus","Volnus Prime","War","War Prime","Whipclaw (Weapon)","Wolf Sledge","Wrath","Xoris","Zenistar")
$tierA.Melee = @("Arca Titron","Atterax","Broken War","Cobra & Crane Prime","Destreza Prime","Dex Nikana","Dragon Nikana","Fragor Prime","Galatine Prime","Guandao Prime","Hirudo","Jat Kusar","Karyst Prime","Kestrel Prime","Korrudo","Lesion","Masseter Prime","Orthos Prime","Paracesis","Pennant","Quassus Prime","Scindo Prime","Skiajati","Syam","Tatsu Prime","Tekko Prime","Tipedo Prime","Venato Prime","Vitrica Prime","Volnus Prime","War Prime","Wolf Sledge","Zenistar","Falcor","Glaive","Gunsen Prime","Halikar Wraith","Hespar","Innodem","Jat Kittag","Kogake Prime","Krohkur","Kronen","Lacera","Nami Skyla Prime","Ninkondi Prime","Okina Prime","Pangolin Prime","Pride","Redeemer","Sampotes","Sarofang Prime","Sigma & Octantis","Silva & Aegis Prime","Slaytra","Sydon","Tenet Agendus","Tenet Exec","Tenet Grigori","Tenet Livia","Twin Basolk","Twin Krohkur","Venka Prime","Verdilac","Vericres","Vinquibus")
function GetTier([string]$cat,[string]$name){
    if($tierS[$cat] -contains $name){ return "S" }
    if($tierA[$cat] -contains $name){ return "A" }
    if($name -match "^Mk1-"){ return "C" }
    return "B"
}

$bows = @("Paris","Paris Prime","Mk1-Paris","Cernos","Cernos Prime","Mutalist Cernos","Rakta Cernos","Proboscis Cernos","Dread","Daikyu","Daikyu Prime","Zhuge","Zhuge Prime","Artemis Bow (Weapon)","Cinta","Attica","Nagantaka","Nagantaka Prime")
$snipers = @("Rubico","Rubico Prime","Vectis","Vectis Prime","Lanka","Vulkar","Vulkar Wraith","Snipetron","Snipetron Vandal","Komorex","Sporothrix","Afentis","Afentis Prime","Perigale","Perigale Prime","Veldt","Kuva Chakkhurr","Chakkhurr")
$shotgunsPri = @("Boar","Boar Prime","Corinth","Corinth Prime","Drakgoon","Hek","Vaykor Hek","Kuva Hek","Kohm","Kuva Kohm","Phantasma","Phantasma Prime","Sobek","Kuva Sobek","Strun","Strun Prime","Strun Wraith","Tigris","Tigris Prime","Sancti Tigris","Arca Plasmor","Tenet Arca Plasmor","Astilla","Astilla Prime","Exergis","Bubonico","Coda Bubonico","Cedo","Cedo Prime")
$launchersPri = @("Penta","Secura Penta","Carmine Penta","Tonkor","Kuva Tonkor","Ogris","Kuva Ogris","Zarr","Kuva Zarr","Lenz","Prisma Lenz","Kuva Bramma","Simulor","Synoid Simulor","Ferrox","Tenet Ferrox","Javlok","Scourge","Scourge Prime","Acceltra","Acceltra Prime","Alternox","Alternox Prime","Ambassador","Basmu","Harpak","Paracyst","Shedu","Stahlta","Tenet Envoy","Thermian RPG","Convectrix")
$shotgunsSec = @("Bronco","Bronco Prime","Akbronco","Akbronco Prime","Kohmak","Twin Kohmak","Detron","Mara Detron","Kuva Brakk","Brakk","Pyrana","Pyrana Prime","Euphona Prime","Arca Scisco","Embolist","Sonicor","Twin Rogga","Aegrit","Angstrum","Kulstar","Castanas","Sancti Castanas","Talons","Pox","Coda Pox")
$statusSec = @("Nukor","Kuva Nukor","Gammacor","Synoid Gammacor","Spectra","Spectra Vandal","Atomos","Tysis","Zakti","Zakti Prime","Kompressa","Kompressa Prime","Cyanex","Acrid","Pox","Castanas","Talons","Coda Tysis","Coda Pox","Staticor","Spira","Spira Prime","Hikou","Hikou Prime","Despair","Kunai","Mk1-Kunai")
$glaives = @("Glaive","Glaive Prime","Cerata","Kestrel","Kestrel Prime","Falcor","Orvius","Xoris","Pathocyst","Coda Pathocyst")
$gunblades = @("Redeemer","Redeemer Prime","Stropha","Vastilok","Sarpa")
$daggers = @("Ceramic Dagger","Dark Dagger","Rakta Dark Dagger","Heat Dagger","Ether Daggers","Karyst","Karyst Prime","Akmagnus","Sheev","Pangolin Sword","Pangolin Prime")
$fists = @("Furax","Furax Wraith","Hirudo","Kogake","Kogake Prime","Obex","Prisma Obex","Tekko","Tekko Prime","Anku","Keratinos","Venka","Venka Prime","Dex Furis","Iron Staff","Pulmonars","Landslide Fists","Shadow Claws")
$wips = @("Atterax","Ceti Lacera","Lacera","Jat Kusar","Scoliac","Lecta","Secura Lecta","Zenistar","Wolf Sledge","Whipclaw (Weapon)","Shattered Lash (Weapon)")

$priTemplates = @{
    crit = @{ label="Crítica Galvanized"; mods=@("galvanized_chamber","galvanized_aptitude","serration","vital_sense","point_strike","critical_delay","hunter_munitions","hammer_shot"); exilus="vigilante_armaments"; arcane="primary_deadhead" }
    status = @{ label="Status Viral"; mods=@("galvanized_chamber","galvanized_aptitude","serration","malignant_force","rime_rounds","thermite_rounds","hammer_shot","vigilante_armaments"); exilus="hunter_munitions"; arcane="primary_merciless" }
    bow = @{ label="Arco Crítico"; mods=@("serration","galvanized_chamber","vital_sense","point_strike","hammer_shot","hunter_munitions","malignant_force","rime_rounds"); exilus="vigilante_armaments"; arcane="primary_deadhead" }
    sniper = @{ label="Sniper Crítica"; mods=@("serration","galvanized_chamber","vital_sense","critical_delay","hammer_shot","hunter_munitions","malignant_force","rime_rounds"); exilus="vigilante_armaments"; arcane="primary_deadhead" }
    shotgun = @{ label="Escopeta"; mods=@("primed_point_blank","hells_chamber","blaze","shell_shock","chilling_reload","accelerated_blast","malignant_force","heated_charge"); exilus="lethal_torment"; arcane="primary_merciless" }
    launcher = @{ label="Lançadora AoE"; mods=@("serration","split_chamber","vital_sense","point_strike","hammer_shot","malignant_force","thermite_rounds","vigilante_armaments"); exilus="primed_shred"; arcane="primary_deadhead" }
}
$secTemplates = @{
    crit = @{ label="Pistola Crítica"; mods=@("hornet_strike","galvanized_diffusion","galvanized_shot","target_cracker","primed_pistol_gambit","lethal_torment","pistol_pestilence","jolt"); exilus="hammer_shot"; arcane="arcane_pistoleer" }
    status = @{ label="Pistola de Status"; mods=@("hornet_strike","galvanized_diffusion","galvanized_shot","target_cracker","pistol_pestilence","jolt","lethal_torment","heated_charge"); exilus="hammer_shot"; arcane="arcane_pistoleer" }
    shotgun = @{ label="Escopeta Secundária"; mods=@("primed_point_blank","hells_chamber","blaze","shell_shock","chilling_reload","accelerated_blast","malignant_force","heated_charge"); exilus="lethal_torment"; arcane="arcane_pistoleer" }
    launcher = @{ label="Lançadora Secundária"; mods=@("hornet_strike","barrel_diffusion","galvanized_shot","target_cracker","pistol_pestilence","jolt","lethal_torment","heated_charge"); exilus="hammer_shot"; arcane="arcane_pistoleer" }
}
$melTemplates = @{
    crit = @{ label="Crítica de Combo"; mods=@("sacrificial_pressure","organ_shatter","berserker_fury","blood_rush","weeping_wounds","condition_overload","primed_reach","sacrificial_steel"); exilus=""; arcane="melee_duplicate" }
    heavy = @{ label="Pesada de Status"; mods=@("primed_pressure_point","organ_shatter","condition_overload","volcanic_blaze","shocking_touch","fever_strike","primed_reach","berserker_fury"); exilus=""; arcane="arcane_fury" }
    glaive = @{ label="Glaive Arremessável"; mods=@("sacrificial_pressure","organ_shatter","berserker_fury","blood_rush","weeping_wounds","condition_overload","volcanic_blaze","primed_reach"); exilus=""; arcane="melee_duplicate" }
    dagger = @{ label="Adaga Rápida"; mods=@("pressure_point","true_steel","organ_shatter","berserker_fury","drifting_contact","condition_overload","volcanic_blaze","fever_strike"); exilus=""; arcane="arcane_fury" }
    fist = @{ label="Punhos Velozes"; mods=@("sacrificial_pressure","true_steel","organ_shatter","berserker_fury","blood_rush","weeping_wounds","condition_overload","primed_reach"); exilus=""; arcane="melee_duplicate" }
}

function PickWeaponTemplate([string]$cat,[string]$name){
    if($cat -eq "Primary"){
        if($bows -contains $name){ return $priTemplates.bow }
        if($snipers -contains $name){ return $priTemplates.sniper }
        if($shotgunsPri -contains $name){ return $priTemplates.shotgun }
        if($launchersPri -contains $name){ return $priTemplates.launcher }
        if($name -match "Ignis|Amprex|Torid|Phage|Synapse|Convectrix|Flux|Glaxion|Quanta|Simulor|Paracyst|Harpak|Bubonico|Cedo|Battacor|Shedu|Stahlta|Ferrox|Javlok|Scourge"){ return $priTemplates.status }
        return $priTemplates.crit
    }
    if($cat -eq "Secondary"){
        if($shotgunsSec -contains $name){ return $secTemplates.shotgun }
        if($statusSec -contains $name){ return $secTemplates.status }
        if($name -match "Angstrum|Kulstar|Aegrit|Castanas|Talons|Pox|Staticor"){ return $secTemplates.launcher }
        return $secTemplates.crit
    }
    if($glaives -contains $name){ return $melTemplates.glaive }
    if($gunblades -contains $name){ return $melTemplates.heavy }
    if($daggers -contains $name){ return $melTemplates.dagger }
    if($fists -contains $name){ return $melTemplates.fist }
    if($wips -contains $name){ return $melTemplates.heavy }
    if($name -match "Scindo|Fragor|Gram|Galatine|Innedom|Innodem|Masseter|Paracesis|Quassus|Vitrica|Volnus|Hespar|War|Broken War|Galvacord|Prisma Skana|Skana Prime|Zenistar|Wolf Sledge|Corufell|Tenet Exec|Tenet Livia|Sampotes|Sydon|Vaykor Sydon"){ return $melTemplates.heavy }
    return $melTemplates.crit
}

function TierStats([string]$tier,[string]$cat){
    $dmg = switch($tier){ "S"{95} "A"{88} "B"{80} default{68} }
    $util = switch($tier){ "S"{72} "A"{66} "B"{58} default{46} }
    if($cat -eq "Melee"){ return @($dmg,45,$util,52) }
    return @($dmg,25,$util,50)
}
function TierForma([string]$tier){ switch($tier){ "S"{4} "A"{3} "B"{3} default{2} } }

# ---------- mescla itens novos do catalogo WFCD (auto-atualizacao de conteudo) ----------
# Se o download falhar (offline), seguem apenas as listas embutidas acima.
$wfcdStats = @{}
try {
    $wfcdTmp = Join-Path $env:TEMP "wbf_wfcd_gen"
    New-Item -ItemType Directory -Force $wfcdTmp | Out-Null
    $excludeGeneric = @("PvP Weapon Comparison","Primary Weapon","Secondary Weapon","Melee Weapon","Rifle","Shotgun","Pistol","Bow","Arm-Cannon","Speargun","Dual Shotguns","Shotgun Sidearm","Thrown","Tome","Secondary Kinship","Primary Mods","Pistol Mods","Zaw","Gunblade","Glaive (Weapon Type)","Weapon Mods","Mods","Ekwana Ii Jai","Ekwana Ii Ruhang","Ekwana Jai","Ekwana Jai Ii","Ekwana Ruhang","Ekwana Ruhang Ii","Jai","Jai Ii","Jayap","Korb","Kroostra","Kwath","Laka","Peye","Plague Akwin","Plague Bokwin","Ruhang","Ruhang Ii","Seekalla","Shtung","Vargeet Ii Jai","Vargeet Ii Ruhang","Vargeet Jai","Vargeet Jai Ii","Vargeet Ruhang","Vargeet Ruhang Ii")
    $excludeFrames = @("Bonewidow","Voidrig","Helminth","Orion & Sirius")
    foreach ($pair in @(@("Primary","primaryList"), @("Secondary","secondaryList"), @("Melee","meleeList"))) {
        $file = Join-Path $wfcdTmp "$($pair[0]).json"
        & curl.exe -s -o $file "https://raw.githubusercontent.com/WFCD/warframe-items/master/data/json/$($pair[0]).json"
        if (Test-Path $file) {
            $catItems = Get-Content $file -Raw -Encoding UTF8 | ConvertFrom-Json
            $names = $catItems | ForEach-Object { $_.name } | Where-Object { $_ -and $excludeGeneric -notcontains $_ }
            $current = (Get-Variable $pair[1] -ValueOnly)
            Set-Variable $pair[1] (@($current) + @($names) | Select-Object -Unique)
            foreach ($wi in $catItems) {
                if (-not $wi.name) { continue }
                $tot = 0.0; if ($wi.totalDamage) { $tot = [double]$wi.totalDamage }
                $spd = 0.0
                if ($wi.attacks -and $wi.attacks[0] -and $wi.attacks[0].speed) { $spd = [double]$wi.attacks[0].speed }
                elseif ($wi.fireRate) { $spd = [double]$wi.fireRate }
                $cc = 0.0; if ($wi.criticalChance) { $cc = [double]$wi.criticalChance }
                $cm = 1.0; if ($wi.criticalMultiplier) { $cm = [double]$wi.criticalMultiplier }
                $dpsVal = $tot * $spd * (1 + $cc * ($cm - 1))
                $disp = 0.0; if ($wi.disposition) { $disp = [double]$wi.disposition }
                if ($dpsVal -gt 0) { $wfcdStats[$wi.name.ToLower()] = @{ dps = $dpsVal; disp = $disp } }
            }
        }
    }
    $wfFile = Join-Path $wfcdTmp "Warframes.json"
    & curl.exe -s -o $wfFile "https://raw.githubusercontent.com/WFCD/warframe-items/master/data/json/Warframes.json"
    if (Test-Path $wfFile) {
        $wfNew = @()
        $knownFrames = @($frameRows | ForEach-Object { ($_ -split "\|", 6)[0].Trim() })
        foreach ($wf in ((Get-Content $wfFile -Raw -Encoding UTF8 | ConvertFrom-Json) | ForEach-Object { $_.name })) {
            if (-not $wf) { continue }
            if ($excludeFrames -contains $wf) { continue }
            if ($wf -match " Prime$" -and $knownFrames -contains ($wf -replace " Prime$","")) {
                $primeFrames = @($primeFrames) + @($wf -replace " Prime$","") | Select-Object -Unique
                continue
            }
            if ($wf -match " Prime$") { continue }
            if ($knownFrames -notcontains $wf -and $wf -notmatch "/|Main") {
                $wfNew += "$wf|caster|B|Confira no Codex do jogo (a tela do item mostra onde farmar).|Warframe novo adicionado automaticamente pelo bot de atualizacao de dados (catalogo WFCD). Monte e ajuste conforme o kit dele.|1) Teste as habilidades na ordem 1-4 e identifique o papel principal. / 2) Use o template de caster como ponto de partida e troque os mods conforme a sinergia. / 3) Publique sua versao em + Nova Build."
            }
        }
        if ($wfNew.Count -gt 0) { $frameRows += $wfNew; Write-Host "Warframes novos via WFCD: $($wfNew -join ', ')" }
    }
} catch { Write-Host "Aviso: mescla WFCD falhou ($($_.Exception.Message)); usando listas embutidas." }

# ---------- prioridade de Rivens por classe de arma ----------
$rivenLines = @{
    "Crítica Galvanized" = @("Chance Crítica + Dano Crítico","Multishot","Dano de Status (elemental da build)","Cadência de Tiro")
    "Status Viral" = @("Chance de Status","Dano de Status","Multishot","Cadência de Tiro")
    "Arco Crítico" = @("Chance Crítica","Dano Crítico","Chance de Status (p/ Hunter Munitions)","Dano do elemento")
    "Sniper Crítica" = @("Chance Crítica + Dano Crítico","Multishot","Chance de Status","Dano do elemento")
    "Escopeta" = @("Multishot","Chance Crítica + Dano Crítico","Cadência de Tiro","Velocidade de Recarga")
    "Lançadora AoE" = @("Chance Crítica + Dano Crítico","Multishot","Chance de Status","Cadência de Tiro")
    "Pistola Crítica" = @("Chance Crítica + Dano Crítico","Multishot","Dano de Status (elemental da build)","Cadência de Tiro")
    "Pistola de Status" = @("Chance de Status","Dano de Status","Multishot","Cadência de Tiro")
    "Escopeta Secundária" = @("Multishot","Chance Crítica + Dano Crítico","Cadência de Tiro","Velocidade de Recarga")
    "Lançadora Secundária" = @("Chance Crítica + Dano Crítico","Multishot","Chance de Status","Cadência de Tiro")
    "Crítica de Combo" = @("Chance Crítica","Dano Crítico","Velocidade de Ataque","Alcance")
    "Pesada de Status" = @("Chance de Status","Dano de Status","Chance Crítica","Velocidade de Ataque")
    "Glaive Arremessável" = @("Chance Crítica","Dano Crítico","Alcance","Chance de Status")
    "Adaga Rápida" = @("Chance Crítica","Dano Crítico","Velocidade de Ataque","Chance de Status")
    "Punhos Velozes" = @("Velocidade de Ataque","Chance Crítica","Dano Crítico","Alcance")
}
$rivenNotes = @{
    "Crítica Galvanized" = "Negativa ideal: -Zoom, -Recoil ou -Impacto. Riven com 2-3 dessas stats já é excelente."
    "Status Viral" = "Negativa ideal: -Zoom ou -Recoil. Status alto mantém os stacks Galvanized sempre cheios."
    "Arco Crítico" = "Negativa ideal: -Zoom (o tiro fica mais reto). Status alto ativa mais o Hunter Munitions."
    "Sniper Crítica" = "Negativa ideal: -Zoom ou -Recoil."
    "Escopeta" = "Multishot é o rei em escopeta. Negativa boa: -Recoil."
    "Lançadora AoE" = "Negativa ideal: -Zoom ou -Recoil."
    "Pistola Crítica" = "Negativa ideal: -Zoom ou -Recoil."
    "Pistola de Status" = "Negativa ideal: -Zoom ou -Recoil. Status em camadas derruba qualquer alvo."
    "Escopeta Secundária" = "Multishot é o rei aqui também. Negativa boa: -Recoil."
    "Lançadora Secundária" = "Negativa ideal: -Zoom ou -Recoil."
    "Crítica de Combo" = "Negativa boa: -Impacto (não atrapalha). Duração de Combo no riven ajuda a manter o multiplicador."
    "Pesada de Status" = "Negativa boa: -Impacto. Status espalhado por todos os tipos = Condition Overload feliz."
    "Glaive Arremessável" = "Alcance ajuda a explosão a pegar o grupo todo. Negativa boa: -Impacto."
    "Adaga Rápida" = "Negativa boa: -Impacto. Velocidade de ataque segura o combo sem esforço."
    "Punhos Velozes" = "Negativa boa: -Impacto. Cadência alta = combo infinito."
}
$curatedRiven = @{
    "Boltor Prime" = @("Chance Crítica + Dano Crítico","Multishot","Chance de Status (Viral)","Cadência de Tiro")
    "Nataruk" = @("Chance Crítica","Dano Crítico","Chance de Status (p/ Hunter Munitions)","Multishot")
    "Tenet Arca Plasmor" = @("Multishot","Chance Crítica + Dano Crítico","Chance de Status","Cadência de Tiro")
    "Phenmor" = @("Chance Crítica + Dano Crítico","Multishot","Chance de Status","Cadência de Tiro")
    "Laetum" = @("Chance Crítica + Dano Crítico","Multishot","Dano de Status (Heat/Toxin)","Cadência de Tiro")
    "Kuva Nukor" = @("Chance de Status","Dano de Status","Multishot","Cadência de Tiro")
    "Dual Ichor" = @("Chance Crítica","Dano Crítico","Velocidade de Ataque","Chance de Status")
    "Hate" = @("Chance Crítica","Dano Crítico","Velocidade de Ataque","Alcance")
    "Xoris" = @("Chance Crítica","Dano Crítico","Alcance","Chance de Status")
}
$curatedRivenNote = @{
    "Boltor Prime" = "Forma Incarnon ama crítico + status. Negativa boa: -Zoom ou -Recoil."
    "Nataruk" = "Negativa ótima: -Impacto (a flecha já perfura) ou -Zoom."
    "Tenet Arca Plasmor" = "Multishot primeiro. Negativa boa: -Recoil."
    "Phenmor" = "Rajada longa = stacks sempre cheios. Negativa boa: -Zoom/-Recoil."
    "Laetum" = "Forma Incarnon sobe com rajada contínua. Negativa boa: -Zoom/-Recoil."
    "Kuva Nukor" = "O feixe empilha status absurdamente rápido; priorize Chance de Status acima de tudo."
    "Dual Ichor" = "Negativa boa: -Impacto. Combo alto transforma tudo em Slash."
    "Hate" = "Negativa boa: -Impacto. Alcance+crítico = foice infinita."
    "Xoris" = "A explosão escala com crítico e status. Negativa boa: -Impacto."
}

# ---------- overrides curados (armas do meta com build especifica) ----------
$weaponOverrides = @{
    "Felarx" = @{ mods=@("primed_point_blank","hells_chamber","blaze","shell_shock","chilling_reload","accelerated_blast","malignant_force","heated_charge"); exilus="lethal_torment"; arcane="primary_merciless"; forma=4; name="Felarx — Incarnon Devoradora"; syn="A forma Incarnon da Felarx transforma a escopeta numa torrente de projéteis em cone. Shotgun mods completos + status mantêm os stacks Galvanized cheios e o Incarnon roendo qualquer grupo."; how="1) Encha a barra Incarnon com tiros normais em grupo.`n2) Ative a forma Incarnon e segure o gatilho no centro da sala.`n3) Headshots mantêm o Merciless stackado.`n4) Recarregue só entre salas." }
    "Torid" = @{ mods=@("serration","galvanized_chamber","galvanized_aptitude","malignant_force","rime_rounds","thermite_rounds","hammer_shot","vigilante_armaments"); exilus="primed_shred"; arcane="primary_merciless"; forma=4; name="Torid — Incarnon de Nuvem Tóxica"; syn="O tiro principal do Torid Incarnon cria uma nuvem de toxina persistente que derrete grupos inteiros — status puro com Galvanized Aptitude."; how="1) Dispare um tiro carregado no centro do grupo.`n2) A nuvem aplica Toxin sozinha — troque de alvo com a secundária de crítico.`n3) Reaplique a nuvem quando ela dissipar.`n4) Use paredes para a nuvem cobrir corredores." }
    "Burston Prime" = @{ mods=@("serration","galvanized_chamber","galvanized_aptitude","vital_sense","critical_delay","malignant_force","rime_rounds","hammer_shot"); exilus="vigilante_armaments"; arcane="primary_deadhead"; forma=4; name="Burston Prime — Incarnon de Rajadas"; syn="O Incarnon troca a rajada de 3 tiros por projéteis explosivos perfurantes. Crítico + Viral fazem o resto em Steel Path."; how="1) Encha a barra Incarnon batendo em inimigos.`n2) Ative e despeje rajadas no grupo.`n3) Headshots stackam o Deadhead.`n4) Volte à forma normal para recarregar stacks." }
    "Acceltra Prime" = @{ mods=@("serration","galvanized_aptitude","malignant_force","thermite_rounds","rime_rounds","hammer_shot","vigilante_armaments","primed_shred"); exilus=""; arcane="primary_deadhead"; forma=4; name="Acceltra Prime — Chuva de Foguetes"; syn="Metralhadora de mini-foguetes com cadência absurda: status Viral+Heat em área com Galvanized Aptitude sempre cheio."; how="1) Segure o gatilho em grupos densos.`n2) Mantenha Viral aplicado (subsume ou secundária).`n3) Headshots alimentam o Deadhead.`n4) Recarregue em pausas curtas entre salas." }
    "Kuva Zarr" = @{ mods=@("serration","split_chamber","vital_sense","point_strike","hammer_shot","malignant_force","thermite_rounds","vigilante_armaments"); exilus="primed_shred"; arcane="primary_deadhead"; forma=4; name="Kuva Zarr — Canhão Explosivo"; syn="O tiro principal explode em área e o tiro alternativo espalha fragmentos. Crítico + Viral/Heat derretem Steel Path em corredores."; how="1) Atire no centro de grupos em corredores.`n2) Use o tiro alternativo (canhão) em pontos de estrangulamento.`n3) Afaste-se da explosão — cuidado com dano próprio.`n4) Recarregue entre salas (Merciless/Deadhead ajudam)." }
    "Dual Toxocyst" = @{ mods=@("hornet_strike","galvanized_diffusion","galvanized_shot","target_cracker","primed_pistol_gambit","lethal_torment","frostbite","heated_charge"); exilus="hammer_shot"; arcane="arcane_pistoleer"; forma=4; name="Dual Toxocyst — Incarnon Akimbo"; syn="A forma Incarnon vira um par de metralhadoras de toxina com cadência insana. Status + crítico com Pistoleer recarregando em headshot."; how="1) Encha a barra Incarnon com headshots.`n2) Ative e segure o gatilho mirando na cabeça.`n3) O Pistoleer recarrega parte das armas em headshot — não solte.`n4) Alterne com uma primária de status para reaplicar Viral." }
    "Ocucor" = @{ mods=@("hornet_strike","galvanized_diffusion","galvanized_shot","target_cracker","primed_pistol_gambit","lethal_torment","heated_charge","convulsion"); exilus="hammer_shot"; arcane="arcane_pistoleer"; forma=4; name="Ocucor — Tentáculos Sentientes"; syn="Os tentáculos da Ocucor saltam entre inimigos e mantêm o DPS sozinhos. Crítico alto + dano de calor para derreter grupos."; how="1) Mire no inimigo mais duro do grupo.`n2) Os tentáculos fazem o resto — reposicione entre grupos.`n3) Headshots stackam Galvanized/Pistoleer.`n4) Em bosses, foque hitbox grande." }
    "Epitaph Prime" = @{ mods=@("hornet_strike","galvanized_diffusion","galvanized_shot","pistol_pestilence","jolt","frostbite","lethal_torment","hammer_shot"); exilus=""; arcane="arcane_pistoleer"; forma=4; name="Epitaph Prime — Blast de Status"; syn="O disparo carregado explode aplicando Blast/Viral em área: a melhor 'arma de preparação' do jogo para deixar alvos macios pra sua arma principal."; how="1) Dispare carregado no centro do grupo.`n2) Troque para sua arma de crítico e finalize.`n3) Reaplique a cada grupo novo.`n4) Em bosses, 2-3 disparos carregados preparam o terreno." }
    "Harmony" = @{ mods=@("sacrificial_pressure","organ_shatter","berserker_fury","blood_rush","weeping_wounds","condition_overload","primed_reach","volcanic_blaze"); exilus=""; arcane="melee_duplicate"; forma=4; name="Harmony — Incarnon Sônica"; syn="A forma Incarnon troca o combo por ondas destrutivas em cone frontal. Crítico + status com o alcance da Primed Reach cobrindo salas."; how="1) Encha a barra Incarnon com ataques leves.`n2) Ative e lance ondas no centro dos grupos.`n3) Mantenha o combo alto para Blood Rush/Weeping Wounds.`n4) Heavy Attacks finalizam alvos marcados." }
    "Sibear" = @{ mods=@("primed_pressure_point","organ_shatter","condition_overload","volcanic_blaze","shocking_touch","fever_strike","primed_reach","berserker_fury"); exilus=""; arcane="arcane_fury"; forma=4; name="Sibear — Martelada Incarnon"; syn="Martelo pesado cuja forma Incarnon vira onda de choque em área. Status elemental completo + Condition Overload transformam cada martelada em explosão."; how="1) Ataques pesados em grupos para encher o Incarnon.`n2) Ative e martelhe o centro da sala.`n3) Status de 3 elementos mantém o Condition Overload no máximo.`n4) Heavy Attacks nos alvos pesados." }
    "Glaive Prime" = @{ mods=@("primed_pressure_point","organ_shatter","condition_overload","volcanic_blaze","shocking_touch","drifting_contact","primed_reach","focus_energy"); exilus=""; arcane="melee_duplicate"; forma=4; name="Glaive Prime — Arremesso Pesado"; syn="Build clássica de arremesso: Heavy Attacks baratos (Focus Energy) soltando a glaive com Condition Overload e status elemental completo."; how="1) Arremesse com Heavy Attack no grupo.`n2) Detone chamando a glaive de volta (Heavy Attack de novo).`n3) Ricocheteie em paredes/corredores.`n4) Recolha e repita — o combo sobe a cada volta." }
    "Redeemer Prime" = @{ mods=@("primed_pressure_point","organ_shatter","condition_overload","volcanic_blaze","shocking_touch","focus_energy","drifting_contact","fever_strike"); exilus=""; arcane="arcane_fury"; forma=4; name="Redeemer Prime — Heavy Attack"; syn="Gunblade de Heavy Attacks: cada tiro carrega junto com a lâmina. Focus Energy deixa o pesado barato e os status elemental fazem o Condition Overload explodir."; how="1) Segure Heavy Attack mirando no peito do grupo.`n2) O disparo+lamina aplicam todos os status de uma vez.`n3) Avance com ataques leves para manter o combo.`n4) Em corredores, o pesado limpa a sala inteira." }
    "Stropha" = @{ mods=@("primed_pressure_point","organ_shatter","condition_overload","volcanic_blaze","shocking_touch","focus_energy","drifting_contact","fever_strike"); exilus=""; arcane="arcane_fury"; forma=4; name="Stropha — Heavy Attack"; syn="Gêmea pesada da Redeemer: Heavy Attacks com disparo elemental em área. Mesma receita de status completo + Condition Overload."; how="1) Heavy Attack no centro do grupo.`n2) Intercale leves para manter o combo.`n3) Aplique status antes de entrar no meio da sala.`n4) Finalize pesados com outro pesado." }
    "Praedos" = @{ mods=@("sacrificial_pressure","organ_shatter","berserker_fury","weeping_wounds","condition_overload","primed_reach","volcanic_blaze","fever_strike"); exilus=""; arcane="melee_duplicate"; forma=4; name="Praedos — Incarnon de Status"; syn="A forma Incarnon do Praedos troca crítico por status massivo com dano em área a cada ataque. Weeping Wounds + Condition Overload fazem a festa."; how="1) Encha a barra Incarnon batendo sem parar.`n2) Ative e gire no meio do grupo.`n3) Mantenha o combo alto — status sobe com ele.`n4) Heavy Attacks nos alvos com todos os status aplicados." }
    "Gram Prime" = @{ mods=@("sacrificial_pressure","true_steel","organ_shatter","berserker_fury","blood_rush","weeping_wounds","condition_overload","primed_reach"); exilus=""; arcane="melee_duplicate"; forma=4; name="Gram Prime — Crítica Pesada"; syn="Espadão de crítico alto com alcance enorme. Blood Rush + Berserker transformam cada giro num moinho de Slash."; how="1) Mantenha o combo alto sem deixar zerar.`n2) Berserker acelera tudo com críticos.`n3) Heavy Attacks finalizam alvos com status.`n4) Use o alcance para bater de longe e tomar menos dano." }
}

# ---------- montagem final ----------
$base = Get-Content ".\builds.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$mods = @($base.mods)
$modIds = @($mods | ForEach-Object { $_.id })
foreach($m in $extraMods){ if($modIds -notcontains $m.id){ $mods += [pscustomobject]$m } }
$arcanes = @($base.arcanes)
# builds geradas (ids wf-*/w-*) sao reconstruídas do zero; só as curadas permanecem como base
$builds = @($base.builds | Where-Object { $_.id -notmatch '^(wf|w)-' })

# correções nas curadas: nome do item base (p/ imagem) e grupo de Warframe = nome base
$rename = @{ "Phenmor Prime (Incarnon)"="Phenmor"; "Phenmor Prime"="Phenmor"; "Boltor Prime (Incarnon)"="Boltor Prime"; "Laetum (Incarnon)"="Laetum"; "Hate (Incarnon)"="Hate"; "Dual Ichor (Incarnon)"="Dual Ichor" }
foreach($b in $builds){
    if($rename.ContainsKey($b.item)){ $b.item = $rename[$b.item] }
    if($b.category -eq "Warframe" -and $b.item -match " Prime$"){ $b.group = ($b.item -replace " Prime$","") }
    elseif(-not $b.group){ $b.group = WeaponGroup $b.item }
    if($b.category -ne "Warframe"){ $b.group = WeaponGroup $b.item }
    if($curatedRiven.ContainsKey($b.item)){ $b | Add-Member -NotePropertyName rivenPriority -NotePropertyValue @($curatedRiven[$b.item]) -Force; $b | Add-Member -NotePropertyName rivenNote -NotePropertyValue $curatedRivenNote[$b.item] -Force }
}

$existing = @{}
foreach($b in $builds){ $existing["$($b.category)|$($b.item.ToLower())"] = $true }

$roleLabels = @{ caster="Nuke de Habilidades"; tank="Tanque"; support="Suporte"; stealth="Furtivo"; speed="Velocidade"; summon="Invocador"; melee="Corpo-a-Corpo"; farmer="Farmador de Loot" }
function AddBuild($b){
    $key = "$($b.category)|$($b.item.ToLower())"
    if($existing.ContainsKey($key)){ return $false }
    $existing[$key] = $true
    $script:builds += $b
    return $true
}

# Warframes base
foreach($row in $frameRows){
    $p = $row -split "\|", 6
    if($p.Count -lt 6){ continue }
    $name=$p[0].Trim(); $role=$p[1].Trim(); $tier=$p[2].Trim(); $farm=$p[3]; $syn=$p[4]; $how=($p[5] -replace " / ", "`n")
    $t = $roleTemplates[$role]
    if(-not $t){ $t = $roleTemplates.caster }
    $b = [pscustomobject][ordered]@{
        id = "wf-" + (Slug $name); name = "$name — $($roleLabels[$role])"; item = $name; category = "Warframe"; tier = $tier
        variant = "Base"; group = $name; pairsWith = "Armas do seu estilo (ver Sinergia)"; pairBuilds = @()
        itemFarm = $farm; aura = $t.aura; exilus = $t.exilus; arcanes = @($t.arcanes); forma = $t.forma
        mods = @($t.mods); stats = @($t.stats); tags = @($roleLabels[$role])
        synergy = $syn; howToUse = $how
    }
    [void](AddBuild $b)
}
# variantes Prime dos Warframes (mesmo papel da base)
$frameByName = @{}
foreach($row in $frameRows){ $p=$row -split "\|",6; if($p.Count -ge 6){ $frameByName[$p[0].Trim()] = $p } }
foreach($baseName in $primeFrames){
    $p = $frameByName[$baseName]
    if(-not $p){ continue }
    $role=$p[1].Trim(); $tier=$p[2].Trim()
    $t = $roleTemplates[$role]; if(-not $t){ $t=$roleTemplates.caster }
    $itemName = "$baseName Prime"
    $b = [pscustomobject][ordered]@{
        id = "wf-" + (Slug $itemName); name = "$itemName — $($roleLabels[$role])"; item = $itemName; category = "Warframe"; tier = $tier
        variant = "Prime"; group = $baseName; pairsWith = "Armas do seu estilo (ver Sinergia)"; pairBuilds = @()
        itemFarm = "Partes Prime em Relíquias (rotação atual no jogo) + Foundry. Blueprint principal pela pesquisa/quest original de $baseName."
        aura = $t.aura; exilus = $t.exilus; arcanes = @($t.arcanes); forma = $t.forma
        mods = @($t.mods); stats = @($t.stats); tags = @($roleLabels[$role], "Prime")
        synergy = $p[4]; howToUse = ($p[5] -replace " / ", "`n")
    }
    [void](AddBuild $b)
}

# Armas: 1 build por item, template por classe
$weaponLabels = @{ Primary="Primária"; Secondary="Secundária"; Melee="Melee" }
foreach($cat in @("Primary","Secondary","Melee")){
    $list = switch($cat){ "Primary"{$primaryList} "Secondary"{$secondaryList} default{$meleeList} }
    foreach($weaponName in $list){
        $wname = $weaponName.Trim()
        if(-not $wname){ continue }
        $tier = GetTier $cat $wname
        $tpl = PickWeaponTemplate $cat $wname
        $variant = if($tier -eq "S" -or $tier -eq "A"){ "Steel Path" } else { "Montagem base" }
        $catPt = $weaponLabels[$cat]
        $syn = "Montagem organizada por classe ($($tpl.label)) para a $catPt $wname. Casa com Warframes de suporte/buff (Dante, Revenant) e com status Viral aplicado por outra arma quando o template é de crítico. Ajuste os elementos duais à sua facção."
        $howSteps = switch($cat){
            "Primary" { "1) Aplique Viral (subsume ou secundária de status) nos alvos resistentes.`n2) Segure rajadas/flecha carregada p/ stackar Galvanized e o arcane.`n3) Mire em pontos fracos p/ críticos e headshots.`n4) Recarregue em pausas entre grupos." }
            "Secondary" { "1) Aplique status com esta arma ou outra de feixe.`n2) Headshots stackam o Arcane Pistoleer.`n3) Alterne com sua primária de crítico p/ finalizar.`n4) Em bosses, foque a hitbox grande." }
            default { "1) Mantenha o combo alto batendo sem parar.`n2) Blood Rush/Weeping Wounds sobem com o combo.`n3) Heavy Attacks finalizam alvos com status aplicado.`n4) Não deixe o combo zerar." }
        }
        $useMods = $tpl.mods; $useExilus = $tpl.exilus; $useArcane = $tpl.arcane; $useForma = (TierForma $tier)
        $useSyn = $syn; $useHow = $howSteps; $useName = "$wname — $($tpl.label)"
        $useRiven = @($rivenLines[$tpl.label]); $useRivenNote = $rivenNotes[$tpl.label]
        if ($curatedRiven.ContainsKey($wname)) { $useRiven = @($curatedRiven[$wname]); $useRivenNote = $curatedRivenNote[$wname] }
        $ovr = $weaponOverrides[$wname]
        if ($ovr) {
            if ($ovr.mods) { $useMods = $ovr.mods }
            if ($ovr.ContainsKey("exilus")) { $useExilus = $ovr.exilus }
            if ($ovr.arcane) { $useArcane = $ovr.arcane }
            if ($ovr.forma) { $useForma = $ovr.forma }
            if ($ovr.syn) { $useSyn = $ovr.syn }
            if ($ovr.how) { $useHow = $ovr.how }
            if ($ovr.name) { $useName = $ovr.name }
        }
        $b = [pscustomobject][ordered]@{
            id = "w-" + (Slug $wname) + "-" + (Slug $cat); name = $useName; item = $wname; category = $cat; tier = $tier
            variant = $variant; group = (WeaponGroup $wname); pairsWith = "Dante / Revenant (suporte) e armas de status Viral"; pairBuilds = @()
            itemFarm = (WeaponFarm $wname); aura = ""; exilus = $useExilus; arcanes = @($useArcane); forma = $useForma
            mods = @($useMods); stats = @(TierStats $tier $cat); tags = @($tpl.label, $catPt, "Tier $tier")
            synergy = $useSyn; howToUse = $useHow
            rivenPriority = @($useRiven); rivenNote = $useRivenNote
        }
        [void](AddBuild $b)
    }
}

# DPS real (base, sem mods) + disposicao do riven, a partir do WFCD
function FmtDps([double]$v) {
    $inv = [Globalization.CultureInfo]::InvariantCulture
    if ($v -ge 1000) { return (($v / 1000).ToString("0.#", $inv) -replace '\.', ',') + "K" }
    return ([Math]::Round($v)).ToString()
}
$catLogRange = @{}
foreach ($catName in @("Primary","Secondary","Melee")) {
    $vals = @()
    foreach ($bb in $builds) {
        if ($bb.category -eq $catName -and $wfcdStats.ContainsKey($bb.item.ToLower())) { $vals += [Math]::Log10($wfcdStats[$bb.item.ToLower()].dps) }
    }
    if ($vals.Count -gt 1) {
        $sorted = $vals | Sort-Object
        $lo = $sorted[[Math]::Max(0, [int]($sorted.Count * 0.02))]
        $hi = $sorted[[Math]::Min($sorted.Count - 1, [int]($sorted.Count * 0.98))]
        $catLogRange[$catName] = @{ min = $lo; max = $hi }
    }
}
foreach ($b in $builds) {
    if ($b.category -eq "Warframe") { continue }
    $st = $wfcdStats[$b.item.ToLower()]
    if (-not $st) { continue }
    $b | Add-Member -NotePropertyName dps -NotePropertyValue (FmtDps $st.dps) -Force
    $b | Add-Member -NotePropertyName disposition -NotePropertyValue ([double]$st.disp) -Force
    $range = $catLogRange[$b.category]
    if ($range -and $b.stats -and $b.stats.Count -ge 4) {
        $span = [Math]::Max(0.001, $range.max - $range.min)
        $score = 30 + [int](70 * (([Math]::Log10($st.dps) - $range.min) / $span))
        if ($score -gt 100) { $score = 100 }
        if ($score -lt 30) { $score = 30 }
        $b.stats[0] = $score
    }
}

$db = [ordered]@{
    version = "1.3.0"
    dbVersion = 20261215
    updatedAt = "2026-12-13"
    gameNote = "Base completa v1.1: todos os Warframes (base + Prime) e todas as armas por categoria. Builds Tier S/A são as curadas/meta; as demais são montagens organizadas por classe — ajuste elemental ao seu estilo. Buffs/nerfs da DE podem mudar o tier."
    mods = $mods
    arcanes = $arcanes
    builds = $builds
}
$json = $db | ConvertTo-Json -Depth 6
[IO.File]::WriteAllText((Join-Path (Get-Location) "builds.json"), $json, (New-Object Text.UTF8Encoding $false))
Write-Host "builds.json gerado: $($builds.Count) builds, $($mods.Count) mods, $($arcanes.Count) arcanes"
$builds | Group-Object category | ForEach-Object { Write-Host "  $($_.Name): $($_.Count)" }




