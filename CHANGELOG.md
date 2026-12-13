# Changelog

## v1.8.0 — 2026-12-13
- Compartilhar builds: botão ⤴ no detalhe copia um código (MIAU1....) da build; "Importar build" na lateral lê o código, valida os mods contra o catálogo (ignora desconhecidos avisando) e salva como build sua

## v1.7.0 — 2026-12-13
- DPS real calculado dos dados do jogo (WFCD): barra de Dano vira percentil logarítmico por categoria e a Visão geral mostra o DPS base (sem mods) + disposição do riven (1–5)
- Curadoria das armas do meta: builds específicas (mods, exilus, arcane, rotação) para Felarx, Torid, Burston Prime, Acceltra Prime, Kuva Zarr, Dual Toxocyst, Ocucor, Epitaph Prime, Harmony, Sibear, Glaive Prime, Redeemer Prime, Stropha, Praedos e Gram Prime

## v1.6.0 — 2026-12-13
- Preferências lembradas entre aberturas: modo lista/grade, filtro de tier, Steel Path/Incarnon, ordenação e tamanho/maximização da janela
- Construtor com calculadora de custo (some os drenos de mods+Aura+Exilus, mostra limite 30/60 com Forma e avisa quando estoura)
- Scrollbar da grade customizada (trilho/polegar arredondados, arrastável) com viewport próprio — rolagem mais leve

## v1.5.0 — 2026-12-13
- Redesign harmonizado: filtros como caixas selecionáveis (chips de Tier, Steel Path/Incarnon e ordenação), categorias da lateral em itens arredondados com bolinha de cor e contador em pill, abas do detalhe em pills, cards com cantos mais suaves, checkbox arredondado no farm e selos circulares nos passos
- Limpeza de interface: botão único "Atualizar" (menu com dados do jogo / nova versão), exportar virou ícone com tooltip, removido o botão duplicado de criar build da lateral e a caixa técnica de informações (resumo discreto com detalhes no tooltip)

## v1.4.0 — 2026-12-13
- Otimizações de fluidez sem perder recursos: busca com índice pré-computado + debounce, imagens pré-escaladas em cache nos avatares, preenchimento via Region nos painéis, grade com double-buffering e tooltip único compartilhado
- Nova seção **Rivens — prioridade** na aba Mods: stats ranqueadas do melhor ao menos importante (com explicação simples e a negativa ideal) para todas as armas; armas exaltadas mostram aviso de que não equipam rivens
- Nomes de mods atualizados (Lethal Torrent, Volcanic Edge)

## v1.3.3 — 2026-12-13
- Fotos dos mods e arcanes na aba Mods (miniatura em cada slot, com fallback de monograma), no checklist de farm (miniatura por item) e preview com foto no construtor de builds
- "Como usar" virou cartões de passo numerados; "Sinergia" com cards de builds parceiras mostrando a foto do item
- Nomes de mods atualizados para os atuais do jogo (Lethal Torrent, Volcanic Edge)

## v1.3.1 — 2026-12-13
- Limpeza de textos: removidas referências a sites de builds de terceiros do programa, da documentação e das notas de release; histórico do repositório reescrito sem essas menções

## v1.3.0 — 2026-12-13
- Modo **Lista** (linhas compactas de largura total, botão "Ver em lista" na lateral) além da grade — navegação rápida pelos 744 itens
- Detalhe com avatar maior do item, custo total de mods no resumo de Forma, farm agrupado por tipo (Item base / Mods / Arcanes / Forma) e atalhos de teclado 1–6 para trocar de aba
- Tooltips de sinergia nos cards, caixa de informações da base na lateral e screenshots no README

## v1.2.0 — 2026-12-13
- Rebatizado para **MiauFrame**, com ícone próprio (gatinho Warframe, `gerar-icone.ps1`) embutido no exe/janela e logo no topo
- Otimizações: grade paginada (96 cards + "Carregar mais"), imagens extraídas sob demanda do zip, base embutida compactada (gzip), imagens em 96px, parser JSON rápido — abertura em ~1,7s
- Correção de crash ao maximizar/redimensionar com 744 cards; cards antigos agora são descartados (handles)
- Log de erros automático em `crash.log` ao lado do exe

## v1.1.0 — 2026-12-13
- Base completa: 744 builds — todos os 69 Warframes base (+ Prime quando existe) e todas as armas (208 Primárias, 161 Secundárias, 251 Melees), com tiers e templates por classe
- Imagens reais dos itens nos cards e no detalhe (wiki oficial da comunidade, embarcadas via `images.zip` gerado no build; pasta `images\` ao lado do exe também é lida)
- Barra superior com gradiente, avatares com foto recortada e contorno accent
- Novos scripts do mantenedor: `gerar-builds.ps1` (regenera a base mantendo as curadas) e `baixar-imagens.ps1` (baixa/converte os ícones)
- Catálogo de mods ampliado (escopetas, Rolling Guard, Primed Pressure Point etc.)

## v1.0.0 — 2026-12-12
- Lançamento inicial: grade de builds (18 builds), detalhe com abas (Visão geral / Mods / Variações / Como farmar / Como usar / Sinergia), checklist de farm persistente, favoritos
- Construtor de builds próprias (+ Nova Build, duplicar, editar, excluir, exportar .txt)
- Catálogo de 72 mods + 12 arcanes com fonte de farm
- Base `builds.json` separada do exe (atualização do meta sem recompilar) + auto-update do exe via `manifest.json` com SHA256
- UI escura customizada (cards arredondados, polaridades coloridas, barras de stats)

## Metas / próximos passos
- [ ] Novas builds conforme atualizações do jogo (Incarnons, Warframes novos, nerfs) — só via `builds.json`
- [ ] Filtro por polaridade/tag combinável e busca por sinergia ("quais builds casam com X?")
- [ ] Importar build colando texto/JSON e compartilhar via arquivo `.wbf.json`
- [ ] Ícones reais de mods/itens (hoje são avatares procedurais por categoria)
- [ ] Estimativa de custo de capacidade (drenos) somando os 8 slots no construtor
- [ ] Modo "só o que falta farmar" cruzando o checklist entre builds do mesmo item
- [ ] Tema claro opcional e escala de fonte
