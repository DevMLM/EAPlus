# EAPlus — Sistema de Gerenciamento de Eventos (Cliente/Servidor TCP)

> **Trabalho Acadêmico — 2º Bimestre**
> Evolução de um projeto original em **C** (estruturas de dados + CSV) para **C#** com arquitetura cliente/servidor TCP, banco SQLite e interface Windows Forms.

Aplicação **C# / .NET 10** para gestão de inscrições em eventos com vagas limitadas e fila de espera automática. O servidor é **TCP multithread** e persiste em **SQLite**; o cliente é **Windows Forms**.

## Origem do projeto

O projeto original (`APS1`) foi desenvolvido em **C**, com persistência em arquivos CSV e uso de estruturas de dados clássicas (hash, fila, pilha, ordenação). Esta versão o reescreve em C# adicionando:

- Comunicação em rede real via **TCP sockets**
- Banco de dados relacional **SQLite** no lugar de CSV
- Interface gráfica **Windows Forms**
- Servidor **multithread** atendendo múltiplos clientes ao mesmo tempo

## Problema real

Eventos (palestras, workshops) têm vagas escassas. É preciso controlar inscrições sem duplicidade, gerenciar uma **fila de espera justa (FIFO)** quando lota e **promover** automaticamente alguém da fila quando uma vaga é liberada.

## Arquitetura

```
   EAPlus.Client  ──────►  EAPlus.Shared  ◄──────  EAPlus.Server
     (WinForms)              (models +              (TCP + SQLite
                              protocolo)              + threads)
```

Cliente e servidor **só conversam por TCP** — não compartilham código além dos contratos do `Shared`.

- **EAPlus.Shared** — entidades (`Evento`, `Participante`, `Inscricao`), protocolo (`Command`, `RequestMessage`, `ResponseMessage`), payloads e DTOs. Serialização JSON compartilhada (`ProtocolJson`).
- **EAPlus.Server** — `TcpListener` que atende **cada cliente em uma thread**; `RequestRouter` despacha comandos para os serviços; camada `Data` (SQLite, modo WAL).
- **EAPlus.Client** — `LoginForm` + `MainForm` (abas por perfil). `ClienteTcp` faz a comunicação.

## Estrutura de arquivos

```
EAPlus/
├── src/
│   ├── EAPlus.Shared/               # Contratos compartilhados
│   │   ├── Evento.cs
│   │   ├── Participante.cs
│   │   ├── Inscricao.cs
│   │   ├── Dtos/
│   │   │   ├── InscricaoView.cs
│   │   │   ├── FilaView.cs
│   │   │   ├── HistoricoView.cs
│   │   │   └── RelatorioDto.cs
│   │   └── Protocol/
│   │       ├── Command.cs
│   │       ├── RequestMessage.cs
│   │       ├── ResponseMessage.cs
│   │       ├── ResponseStatus.cs
│   │       ├── ProtocolJson.cs
│   │       └── Payloads/
│   │           ├── InscreverPayload.cs
│   │           ├── CadastrarEventoPayload.cs
│   │           ├── EmailPayload.cs
│   │           ├── BuscarEventoPayload.cs
│   │           ├── LoginAdminPayload.cs
│   │           └── RelatorioPayload.cs
│   │
│   ├── EAPlus.Server/               # Servidor TCP headless
│   │   ├── Program.cs               # TcpListener + Thread por cliente
│   │   ├── Data/
│   │   │   └── Db.cs                # SQLite: schema, migração, seed
│   │   ├── Network/
│   │   │   └── RequestRouter.cs     # Despacha Command → Service
│   │   └── Services/
│   │       ├── EventoService.cs
│   │       ├── InscricaoService.cs  # lock(_gate) para thread-safety
│   │       ├── HistoricoService.cs
│   │       ├── RelatorioService.cs
│   │       └── AuthService.cs
│   │
│   └── EAPlus.Client/               # Interface Windows Forms
│       ├── Program.cs
│       ├── Network/
│       │   └── ClienteTcp.cs        # Envia requisição, lê resposta
│       └── Forms/
│           ├── LoginForm.cs         # Login usuário (e-mail) ou admin (senha)
│           └── MainForm.cs          # Abas por perfil (usuário / admin)
```

## Protocolo TCP

Mensagens são **JSON em uma linha** (delimitador `\n`). Uma conexão por requisição.

```jsonc
// Requisição
{ "Command": "Inscrever", "Payload": "{\"Email\":\"ana@x.com\",\"NomeEvento\":\"Workshop de Vue\"}" }
// Resposta
{ "Status": "Ok", "Message": "Inscricao confirmada!", "Data": "" }
```

## Estruturas de dados → SQLite

| Conceito (projeto original em C) | Equivalente neste projeto |
|---|---|
| Tabela hash por e-mail | índice `UNIQUE` em `Participantes.Email` |
| Fila (FIFO) de espera | tabela `FilaEspera` + `ORDER BY CriadoEm ASC` |
| Pilha (LIFO) de histórico | tabela `Historico` + `ORDER BY Id DESC` |
| Ordenação / busca | `ORDER BY` / `WHERE` com índices do SQLite |

## Como rodar

Pré-requisito: **.NET 10 SDK**.

**1. Servidor** (terminal 1):
```powershell
dotnet run --project src\EAPlus.Server
```
Cria o banco `eaplus.db` (com 3 eventos de exemplo) e fica escutando em `127.0.0.1:5000`.

**2. Cliente** (pode abrir vários):
```powershell
dotnet run --project src\EAPlus.Client
```

- **Usuário**: informe um e-mail → listar eventos, inscrever-se, cancelar, ver minhas inscrições e fila de espera.
- **Administrador**: senha `admin123` → cadastrar/remover eventos, ver todas as inscrições/fila/histórico, remover inscrições específicas, gerar relatório com filtros e exportar em `.csv` ou `.txt`.

## Demonstração de concorrência

Abra **2 ou mais clientes** ao mesmo tempo e opere simultaneamente: o servidor loga cada requisição com o ID da thread que a atendeu, provando o atendimento concorrente.

