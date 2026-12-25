| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Como contribuir

Contribuições para The Counterspy são bem-vindas.

Este é um jogo didático, então o código é feito para ser lido tanto quanto jogado.
Contribuições podem incluir correções de bugs, ideias de jogabilidade, ajustes de equilíbrio,
traduções, melhorias na documentação e código mais claro.

## Issues

Use issues para relatar bugs, propor ideias ou discutir mudanças significativas.

Para um bug, informe quando possível:

* Versão do jogo (mostrada no menu principal) e sistema operacional
* Dispositivo usado (teclado ou controle)
* Contrato, e se era a campanha ou uma missão rápida
* Passos para reproduzir, o que aconteceu e o que você esperava

Para uma ideia, explique a motivação e como ela muda o jeito de jogar.

## Pull Requests

Mantenha os pull requests focados e explique o que mudou e por quê.

Para mudanças significativas (novos modos, novos contratos, mudanças de arquitetura), abra uma
issue antes para discutir a proposta.

Antes de abrir um pull request:

* Rode `dotnet build` e `dotnet test`. Avisos são erros, então o build precisa sair limpo.
* Jogue a mudança pelo menos uma vez: os testes não mostram se algo é divertido.

## Diretrizes de código

As contribuições devem:

* Manter `Core/` livre do MonoGame: as regras continuam testáveis sem janela.
* Comunicar por eventos (`EventBus`) em vez de chamadas diretas entre sistemas.
* Documentar todo membro público com `/// <summary>`; o build falha sem isso.
* Escrever cada `using` explicitamente (usings implícitos estão desligados).
* Adicionar ou atualizar testes em `tests/` para mudanças em `Core/`.
* Escrever os comentários do código em inglês e explicar o porquê, não só o quê: as pessoas
  aprendem com eles.
* Manter as regras de furtividade em `Core/Suspicion.cs` e `Core/Mission.cs`, cobertas por testes
  em `MissionTests.cs`.
* Sustentar mudanças de equilíbrio com números da simulação (veja as
  [Receitas](docs/03-how-to/README.pt-BR.md#ajustar-a-dificuldade)).

## Traduções

O jogo está disponível em inglês, português do Brasil, espanhol, italiano e alemão; a
documentação, em inglês e português do Brasil.

* Os textos do jogo ficam em `scripts/generate-texts.cs`, com todos os idiomas lado a lado.
  Adicione a linha ali e rode `dotnet run scripts/generate-texts.cs`; não edite os arquivos
  JSON à mão.
* Os textos só podem usar caracteres Latin-1 (a faixa incluída nas fontes) e devem ser
  curtos, porque botões e linhas de menu têm largura fixa.
* Os textos da história (briefings, epílogos, falas dos guardas e pistas) fazem parte do
  jogo: um texto novo precisa de todos os idiomas também.
* Uma mudança na documentação deve chegar a todos os idiomas. Se você não puder traduzir,
  mude a versão em inglês e avise no pull request.
* Falantes nativos são especialmente bem-vindos para revisar as traduções existentes.

## Recursos visuais e sonoros

A arte é feita de formas simples, e todo som e música são sintetizados pelo código. Não
adicione imagens, sons, músicas ou fontes que você não tenha o direito de compartilhar.
Fontes novas precisam de uma licença que permita redistribuição, como a SIL Open Font
License.

## Discussões

Perspectivas diferentes são bem-vindas. Critique ideias e código, não pessoas, e mantenha as
discussões construtivas.

## Licença

Ao contribuir, você concorda que suas contribuições podem ser distribuídas sob a
[Licença MIT](LICENSE) do projeto.
