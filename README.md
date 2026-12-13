# MiauFrame — Warframe Builds

<p align="center"><img src="miaufame-icon.png" width="120" alt="MiauFrame"></p>

App **portátil** (um único `.exe`, sem instalar nada) para montar e consultar builds de **Warframe**: grade de cards selecionável com **fotos dos itens**, ao clicar abre a build com mods em grade igual ao Arsenal, variações, plano de farm item a item, rotação de uso e sinergia ("com o que casa").

![platform](https://img.shields.io/badge/platform-Windows-lightgrey) ![version](https://img.shields.io/badge/version-1.5.0-blue) ![builds](https://img.shields.io/badge/builds-744-green) ![license](https://img.shields.io/badge/license-MIT-green)

<p align="center">
  <img src="screenshot-grade.jpg" width="760" alt="Grade de builds do MiauFrame (janela em fullscreen)">
</p>

## Como usar

1. Baixe `MiauFrame.exe` (sozinho já funciona — a base de builds vai embutida) ou o `MiauFrame_Portable.zip` (exe + `builds.json` solto, que dá pra atualizar sem trocar o exe).
2. Abra o `.exe` (pode ficar em qualquer pasta ou pen drive).
3. **Grade**: cada card é uma build pronta — item, nome da build, tier (S/A/B), Forma(s) e "casa com". Filtre pela esquerda (categoria, tier, só Steel Path/Incarnon, ordenação), busque com `Ctrl+F` e favorite com `☆`.
4. **Clique no card** para abrir a build:
   - **Mods**: grade 4×2 igual ao jogo (polaridade colorida, custo, efeito; passe o mouse para ver onde farmar), com Aura, Exilus e Arcanes embaixo e a contagem de Forma/polaridades.
   - **Variações**: outras builds do mesmo item (ex.: as duas variantes do Volt).
   - **Como farmar**: checklist item a item (item base, cada mod, arcane e Forma) com a fonte de drop — marque conforme pegar; o progresso salva sozinho.
   - **Como usar**: rotação passo a passo.
   - **Sinergia**: com que Warframe/arma ela casa e builds parceiras clicáveis.
5. **+ Nova Build** (`Ctrl+N`): monte a sua — nome, item, categoria/tier, clique nos mods do catálogo para preencher os 8 slots (clique no slot remove), Aura/Exilus/Arcanes, sinergia e rotação. Salva em "Minhas builds" e aparece nas Variações do item.
6. **Duplicar como minha** (no detalhe de builds da comunidade) e **Exportar .txt** completam o fluxo.

### Atalhos

`Ctrl+F` busca · `Ctrl+N` nova build · `Esc` volta para a grade · teclas `1`–`6` trocam de aba no detalhe · botão "Ver em lista" na lateral alterna grade/lista.

## Funcionalidades

- **744 builds**: todos os 69 Warframes (+ variantes Prime) e todas as armas das categorias Primária/Secundária/Melee do wiki — Tier S/A curados (meta) e montagens organizadas por classe nas demais, sempre com variações por família de item
- **Imagens reais** de cada item nos cards e no detalhe (ícones do WARFRAME Wiki, embarcados no exe; sem imagem, cai para o avatar procedural)
- Catálogo de 84 mods e 12 arcanes com efeito **e onde farmar**
- Base gerada por `gerar-builds.ps1` (tabelas de Warframes/armas no script) e imagens por `baixar-imagens.ps1`
- Checklist de farm persistente por build, favoritos, builds próprias (criar/editar/duplicar/excluir)
- Exportar build como `.txt`
- Ajuda integrada ("? Como usar")

## Atualizações junto com o jogo (meta)

O app separa **código** de **dados**:

- **`builds.json`** é a base (builds, mods, tiers). Ela pode ficar solta ao lado do exe ou ser baixada pela internet — assim, quando o meta mudar (buff/nerf, nova arma Incarnon, novo arcane), basta publicar um `builds.json` novo no GitHub e o botão **⟳ Dados do jogo** atualiza tudo **sem trocar o exe**.
- **Auto-update do app**: com a URL do `manifest.json` configurada (botão `⚙`), o botão **⬆ Novo App** baixa o exe novo, confere o **SHA256** e se atualiza sozinho.

Ordem de leitura da base: `builds.json` baixada (AppData) > ao lado do exe > embutida no exe — sempre a de maior `dbVersion`.

## Publicar no GitHub (mantenedor)

```powershell
powershell -ExecutionPolicy Bypass -File .\publicar-github.ps1
```

O script instala Git/GitHub CLI se precisar, faz login, cria o repo, compila o exe, faz push, cria a Release com o exe, gera o `manifest.json` e imprime as URLs prontinhas pra colar no app (botão `⚙`).

Para atualizar só os dados/meta depois de uma atualização do jogo: edite `builds.json` (suba `dbVersion` e `version`), rode o script de novo — ele publica o commit; quem usa o app clica em **⟳ Dados do jogo**.

## Compilar do código-fonte

Requer apenas o compilador do .NET Framework que já vem no Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Estrutura: `Program.cs` · `MainForm.cs` (grade/detalhe/farm) · `BuilderForm.cs` (criar builds) · `Theme.cs` (visual) · `DataStore.cs` (persistência/updates/imagens) · `Models.cs` · `builds.json` (base de dados) · `gerar-builds.ps1` (gera a base) · `baixar-imagens.ps1` (baixa os ícones do wiki para `images\`).

## Dados do usuário (portátil)

Favoritos, checklist de farm, suas builds e URLs de atualização ficam em `warframeforge-user.json` **ao lado do exe** (se a pasta não for gravável, em `%AppData%\WarframeBuildForge`). Apagar esse arquivo não afeta as builds da comunidade.

## Aviso

Projeto de fã, sem vínculo com a Digital Extremes. Warframe é marca de seus respectivos donos. Builds montadas a partir de guias públicos da comunidade — confira as notas de atualização do jogo, pois buffs/nerfs mudam o meta.

## Licença

MIT — veja [LICENSE](LICENSE).
