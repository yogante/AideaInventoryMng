# 05\_docker-setup.md

## 1\. 文書の目的

本書は、AideaInventoryMng を Windows / macOS の Docker Desktop 上で同じ構成により起動し、将来的な AWS 環境への移行にも利用できるようにするための Docker 環境設計・構築手順を定義する。

本書は 2026-12-21 時点のプロジェクト構成と確認済みのソースコードを基に作成する。まだ実装・動作確認していない項目は「未実装」「要確認」と明記し、実施済みと混同しない。

## 2\. 対象システム

|項目|内容|
|-|-|
|システム名|AideaInventoryMng|
|API|ASP.NET Core Web API|
|Web|Blazor Web App（Interactive Server）|
|.NET|.NET 10|
|ORM|Entity Framework Core 10|
|DB|PostgreSQL 18|
|認証|ASP.NET Core Identity + JWT Bearer|
|APIドキュメント|Swagger（Development環境）|
|テスト|xUnit|
|コンテナ実行環境|Docker Desktop / Docker Compose|
|開発PC|Windows / macOS|

### 2.1 ソリューション構成

```text
AideaInventoryMng/
├─ AideaInventoryMng.slnx
├─ AideaInventoryMng/
│  ├─ AideaInventoryMng.csproj
│  ├─ Program.cs
│  ├─ Data/
│  │  ├─ ApplicationDbContext.cs
│  │  ├─ IdentityRoleSeeder.cs
│  │  └─ IdentityAdminSeeder.cs
│  ├─ Models/
│  └─ Services/
├─ AideaInventoryMng.Web/
│  ├─ AideaInventoryMng.Web.csproj
│  ├─ Program.cs
│  ├─ Services/
│  │  └─ AuthService.cs
│  └─ Components/
└─ AideaInventoryMng.Tests/
```

## 3\. Docker構成方針

### 3.1 採用構成

Docker Compose で以下の3コンテナを起動する。

1. `web`：Blazor Webアプリケーション
2. `api`：ASP.NET Core Web API
3. `db`：PostgreSQL 18

```text
                       開発PCのブラウザー
                               |
                               | http://localhost:8080
                               v
                    +----------------------+
                    |     web container    |
                    | Blazor Web App       |
                    | ASP.NET Core :8080   |
                    +----------------------+
                               |
                               | http://api:8080
                               | Docker内部ネットワーク
                               v
                    +----------------------+
                    |     api container    |
                    | ASP.NET Core API     |
                    | ASP.NET Core :8080   |
                    +----------------------+
                               |
                               | db:5432
                               | Docker内部ネットワーク
                               v
                    +----------------------+
                    |     db container     |
                    | PostgreSQL 18        |
                    |        :5432         |
                    +----------------------+
                               |
                               v
                    Docker named volume
                    PostgreSQLデータ永続化
```

### 3.2 コンテナ間通信

|接続元|接続先|接続先アドレス|用途|
|-|-|-|-|
|ブラウザー|web|`http://localhost:8080`|Web画面|
|web|api|`http://api:8080/`|API呼び出し|
|api|db|`db:5432`|PostgreSQL接続|

Docker Compose のサービス名が内部DNS名となるため、コンテナ間通信に `localhost` は使用しない。

* Webコンテナ内の `localhost` はWebコンテナ自身を指す。
* APIコンテナ内の `localhost` はAPIコンテナ自身を指す。
* APIへの接続には `api`、DBへの接続には `db` を使用する。

### 3.3 ポート公開方針

|サービス|コンテナポート|ホスト公開|方針|
|-|-:|-:|-|
|web|8080|8080|ブラウザーからアクセスするため公開|
|api|8080|なし（初期構成）|Webコンテナからのみアクセス|
|db|5432|なし|Docker内部からのみアクセス|

APIをホストPCから直接デバッグする必要が生じた場合に限り、APIのホスト側ポート公開を追加する。PostgreSQLのポートは原則として公開しない。

## 4\. Docker関連ファイル

リポジトリのルートに Compose ファイルと共通設定を配置し、各アプリケーションプロジェクトにDockerfileを配置する。

```text
AideaInventoryMng/
├─ .dockerignore
├─ .env                  # ローカル専用・Git管理対象外
├─ .env.example          # 値の例のみ・Git管理対象
├─ docker-compose.yml
├─ AideaInventoryMng/
│  └─ Dockerfile
└─ AideaInventoryMng.Web/
   └─ Dockerfile
```

### 4.1 API Dockerfile

配置先：`AideaInventoryMng/Dockerfile`

ビルドコンテキストはリポジトリルートとする。これにより、プロジェクトファイルをルートから相対指定してコピーできる。

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AideaInventoryMng/AideaInventoryMng.csproj AideaInventoryMng/
RUN dotnet restore AideaInventoryMng/AideaInventoryMng.csproj

COPY AideaInventoryMng/ AideaInventoryMng/
RUN dotnet publish AideaInventoryMng/AideaInventoryMng.csproj \\
    -c Release \\
    -o /app/publish \\
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE\_HTTP\_PORTS=8080
EXPOSE 8080

ENTRYPOINT \["dotnet", "AideaInventoryMng.dll"]
```

### 4.2 Web Dockerfile

配置先：`AideaInventoryMng.Web/Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AideaInventoryMng.Web/AideaInventoryMng.Web.csproj AideaInventoryMng.Web/
RUN dotnet restore AideaInventoryMng.Web/AideaInventoryMng.Web.csproj

COPY AideaInventoryMng.Web/ AideaInventoryMng.Web/
RUN dotnet publish AideaInventoryMng.Web/AideaInventoryMng.Web.csproj \\
    -c Release \\
    -o /app/publish \\
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE\_HTTP\_PORTS=8080
EXPOSE 8080

ENTRYPOINT \["dotnet", "AideaInventoryMng.Web.dll"]
```

注：実際のWebアセンブリ名が異なる場合は、Webプロジェクトの `.csproj` の `AssemblyName` / `TargetName` に合わせてENTRYPOINTを修正する。

### 4.3 .dockerignore

配置先：リポジトリルート `.dockerignore`

```dockerignore
\*\*/bin/
\*\*/obj/
\*\*/.vs/
\*\*/TestResults/
.git/
.gitignore
.env
.env.\*
!.env.example
```

`.env` をDockerビルドコンテキストに含めない。`.env.example` は秘密情報を含まない場合に限り管理対象とする。

## 5\. 環境変数・秘密情報

### 5.1 設定キー

APIの `Program.cs` は次の設定を必要とする。

|環境変数|アプリ設定キー|用途|
|-|-|-|
|`ConnectionStrings\_\_DefaultConnection`|`ConnectionStrings:DefaultConnection`|PostgreSQL接続|
|`Jwt\_\_Key`|`Jwt:Key`|JWT署名キー（Base64形式）|
|`Jwt\_\_Issuer`|`Jwt:Issuer`|JWT発行者|
|`Jwt\_\_Audience`|`Jwt:Audience`|JWT対象者|
|`Jwt\_\_ExpirationMinutes`|`Jwt:ExpirationMinutes`|JWT有効期間|
|`BootstrapAdmin\_\_Email`|`BootstrapAdmin:Email`|初期Adminメール|
|`BootstrapAdmin\_\_Password`|`BootstrapAdmin:Password`|初期Adminパスワード|
|`BootstrapAdmin\_\_FullName`|`BootstrapAdmin:FullName`|初期Admin氏名|

.NETの環境変数設定では、階層区切り文字 `:` の代わりに `\_\_`（アンダースコア2つ）を使用する。

### 5.2 .env の管理

`.env` はローカル環境だけに置き、Gitへコミットしない。実際のパスワード、JWTキー、接続文字列をチャット、ソースコード、`.env.example` に記載しない。

`.env.example` には次のようなプレースホルダーだけを記載する。

```dotenv
POSTGRES\_DB=aidea\_inventory\_docker\_db
POSTGRES\_USER=aidea\_app
POSTGRES\_PASSWORD=replace\_with\_local\_password

JWT\_KEY=replace\_with\_base64\_encoded\_32\_byte\_or\_longer\_key
JWT\_ISSUER=AideaInventoryMng
JWT\_AUDIENCE=AideaInventoryMng.Web
JWT\_EXPIRATION\_MINUTES=30

BOOTSTRAP\_ADMIN\_EMAIL=admin@example.local
BOOTSTRAP\_ADMIN\_PASSWORD=replace\_with\_strong\_password
BOOTSTRAP\_ADMIN\_FULLNAME=Docker Admin

WEB\_API\_BASE\_URL=http://api:8080/
```

`.env` は `.env.example` をコピーして作成し、ローカル専用の値に置き換える。

JWTキーは十分な長さのランダムなバイト列をBase64エンコードした値を使用する。APIの現在の実装は `Convert.FromBase64String(jwtKey)` で読み込むため、通常の平文文字列をそのまま設定しない。

### 5.3 DB接続文字列

APIコンテナからDBへ接続する文字列の形式：

```text
Host=db;Port=5432;Database=<POSTGRES\_DB>;Username=<POSTGRES\_USER>;Password=<POSTGRES\_PASSWORD>
```

ホストPC上のPostgreSQLや既存の開発DBへ接続しない。Docker専用DB名を使用する。

## 6\. docker-compose.yml の構成

以下は採用する基本構成案である。実装時に `.env` の変数名と合わせる。

```yaml
services:
  db:
    image: postgres:18
    container\_name: aidea-db
    environment:
      POSTGRES\_DB: ${POSTGRES\_DB}
      POSTGRES\_USER: ${POSTGRES\_USER}
      POSTGRES\_PASSWORD: ${POSTGRES\_PASSWORD}
    volumes:
      - postgres\_data:/var/lib/postgresql
    healthcheck:
      test: \["CMD-SHELL", "pg\_isready -U ${POSTGRES\_USER} -d ${POSTGRES\_DB}"]
      interval: 5s
      timeout: 5s
      retries: 10
    restart: unless-stopped

  api:
    build:
      context: .
      dockerfile: AideaInventoryMng/Dockerfile
    container\_name: aidea-api
    environment:
      ASPNETCORE\_ENVIRONMENT: Production
      ASPNETCORE\_HTTP\_PORTS: 8080
      ConnectionStrings\_\_DefaultConnection: Host=db;Port=5432;Database=${POSTGRES\_DB};Username=${POSTGRES\_USER};Password=${POSTGRES\_PASSWORD}
      Jwt\_\_Key: ${JWT\_KEY}
      Jwt\_\_Issuer: ${JWT\_ISSUER}
      Jwt\_\_Audience: ${JWT\_AUDIENCE}
      Jwt\_\_ExpirationMinutes: ${JWT\_EXPIRATION\_MINUTES}
      BootstrapAdmin\_\_Email: ${BOOTSTRAP\_ADMIN\_EMAIL}
      BootstrapAdmin\_\_Password: ${BOOTSTRAP\_ADMIN\_PASSWORD}
      BootstrapAdmin\_\_FullName: ${BOOTSTRAP\_ADMIN\_FULLNAME}
    depends\_on:
      db:
        condition: service\_healthy
    restart: unless-stopped

  web:
    build:
      context: .
      dockerfile: AideaInventoryMng.Web/Dockerfile
    container\_name: aidea-web
    environment:
      ASPNETCORE\_ENVIRONMENT: Production
      ASPNETCORE\_HTTP\_PORTS: 8080
      WEB\_API\_BASE\_URL: ${WEB\_API\_BASE\_URL}
    ports:
      - "8080:8080"
    depends\_on:
      - api
    restart: unless-stopped

volumes:
  postgres\_data:
```

### 6.1 PostgreSQL 18のボリューム

PostgreSQL公式イメージ18系では、データディレクトリ構成が従来バージョンと異なるため、上記のように `/var/lib/postgresql` を名前付きボリュームにマウントする。

PostgreSQLのメジャーバージョンを変更する場合は、データ互換性とボリューム移行手順を別途確認する。

### 6.2 起動順序とヘルスチェック

`depends\_on` の `service\_healthy` により、DBが接続受付可能になってからAPIを起動する。ただし、DBが起動したこととテーブルが作成済みであることは別である。EF Coreマイグレーションを実行する仕組みが必要となる（第7章）。

## 7\. EF Coreマイグレーションと初期データ

### 7.1 現状

2026-12-21時点で確認したAPI `Program.cs` には `Database.Migrate()` / `MigrateAsync()` の呼び出しがない。

API起動時には以下のSeederが順番に実行される。

1. `IdentityRoleSeeder.SeedAsync()`
2. `IdentityAdminSeeder.SeedAsync()`

`IdentityAdminSeeder` は `BootstrapAdmin:Email`、`BootstrapAdmin:Password`、`BootstrapAdmin:FullName` を必要とし、ユーザー作成後にAdminロールを割り当てる。

したがって、Identityテーブルを含むDBスキーマが事前に存在しない場合、Seederは正常に実行できない。

### 7.2 マイグレーション一覧（確認済み）

|Migration|内容|
|-|-|
|`20261106083933\_InitialCreate`|初期スキーマ|
|`20261112024837\_UpdateStocktakeLineDifferenceConstraint`|棚卸明細制約更新|
|`20261124054504\_AddVersionToWarehousesAndLocations`|倉庫・ロケーションのVersion追加|
|`20261216014216\_AddIdentityTables`|Identityテーブル追加|

### 7.3 採用前に決定・実装する事項

Docker初回起動時にマイグレーションを適用する方式を確定する必要がある。候補は次の2つ。

* **方式A：API起動時に `Database.MigrateAsync()` を実行する。** 実装が比較的簡単。ただし複数APIインスタンスの同時起動、権限、起動失敗時の扱いを考慮する。
* **方式B：APIとは別の一回限りのMigrationサービスを実行する。** アプリ起動とDBスキーマ更新を分離できるが、Composeとイメージ構成が少し複雑になる。

現時点ではProgram.csにマイグレーション処理が存在しないため、Docker初回起動が完了する状態にはまだなっていない。方式を決めて実装・検証するまでは「Docker構築完了」としない。

マイグレーションはDocker専用DBだけに適用し、既存の開発DB `aidea\_inventory\_db` およびテストDB `aidea\_inventory\_test\_db` に誤って適用しない。

## 8\. HTTPSと内部通信

現在のAPI `Program.cs` には `app.UseHttpsRedirection()` が常時設定されている。

初期Docker構成では、WebからAPIへの内部通信を `http://api:8080/` とする。コンテナ内でHTTPSポートを構成しない場合、ASP.NET CoreのHTTPSリダイレクトミドルウェアはHTTPSポートを解決できず、警告を出す可能性がある。これを前提に動作確認し、ログとHTTP応答を確認する。

本番公開時は、TLSを終端するリバースプロキシまたはAWS側のHTTPS対応構成を別途設計する。外部公開時にHTTP通信のまま運用しない。

ローカル開発環境の既存HTTPS設定を不用意に壊さない。必要であれば環境別にリダイレクトを制御する。

## 9\. WebからAPIへの接続設定

現在のWeb `Program.cs` は `HttpClient` のBaseAddressを `https://localhost:7139/` としている。

この値はDocker内では使用できない。WebコンテナからはComposeのサービス名でAPIへ接続するため、環境変数 `WEB\_API\_BASE\_URL` を読み込む実装に変更する。

想定値：

|実行環境|API BaseAddress|
|-|-|
|Windows / macOS ローカル実行|`https://localhost:7139/`（現行設定）|
|Docker Compose|`http://api:8080/`|

Webの `AuthService` を含むすべてのAPI呼び出しが、同じ設定済みHttpClientを利用していることを確認する。

## 10\. Dockerの起動・停止・確認コマンド

リポジトリルートで実行する。

### 10.1 設定ファイルの確認

```bash
docker compose config
```

環境変数不足やCompose構文エラーがないことを確認する。出力に秘密情報が含まれる可能性があるため、ログ共有時は必ずマスキングする。

### 10.2 ビルドと起動

```bash
docker compose build
docker compose up -d
```

### 10.3 コンテナ状態

```bash
docker compose ps
```

### 10.4 ログ確認

```bash
docker compose logs -f db
docker compose logs -f api
docker compose logs -f web
```

### 10.5 停止

```bash
docker compose down
```

### 10.6 停止してデータを保持

`docker compose down` は通常、名前付きボリュームを削除しない。DBデータは `postgres\_data` に保持される。

### 10.7 DBデータを含めて初期化

```bash
docker compose down -v
```

**注意：** `-v` はPostgreSQLの名前付きボリュームを削除する。Docker環境のDBデータがすべて失われるため、初期化目的以外では実行しない。

### 10.8 ブラウザー確認

```text
http://localhost:8080
```

APIをホストに公開していない初期構成では、ホストブラウザーからAPIポートへ直接アクセスできない。SwaggerはAPIのDevelopment環境でのみ有効化される現行実装であるため、DockerのProduction設定では表示されない。

## 11\. DB・認証の動作確認

Docker起動後、最低限以下を確認する。

1. DBコンテナがhealthyになる。
2. APIがDBへ接続できる。
3. EF Coreマイグレーションが適用され、必要なテーブルが存在する。
4. IdentityRoleSeederがAdmin/Userロールを登録する。
5. IdentityAdminSeederが初期Adminを作成し、Adminロールを割り当てる。
6. Web画面が表示される。
7. WebからAPIへHTTP通信できる。
8. 初期Adminでログインできる。
9. JWTを利用する認証必須APIを呼び出せる。
10. Webログアウト後に認証状態が解除される。

初期Adminのパスワードは検証後もログや画面共有に露出させない。

## 12\. データベース環境の分離

|DB|用途|Dockerからの接続|
|-|-|-|
|`aidea\_inventory\_db`|既存のローカル開発DB|接続禁止|
|`aidea\_inventory\_test\_db`|xUnitテストDB|接続禁止|
|`aidea\_inventory\_docker\_db`|Docker専用DB|接続対象|

DockerのDBは名前付きボリュームで永続化する。既存の開発DBやテストDBとデータを共有しない。

## 13\. Windows / macOS 共通運用

Docker DesktopとDocker Composeを利用する。Docker HubアカウントはWindowsとmacOSで同じものを利用できるが、各PCのローカルイメージ・コンテナ・ボリュームは別管理である。

同じ構成を再現するため、次をGitで共有する。

* Dockerfile
* `docker-compose.yml`
* `.dockerignore`
* `.env.example`

次は各PCのローカルに保持し、Gitに登録しない。

* `.env`
* PostgreSQLの実データ（Docker volume）
* JWT署名キー
* 初期Adminパスワード

## 14\. セキュリティ方針

* DBポート5432をホストやインターネットへ公開しない。
* 初期AdminパスワードとJWTキーをソースコードに書かない。
* `.env` をGitへコミットしない。
* 本番環境ではHTTPSを必須とする。
* 本番環境の秘密情報は、将来的にAWS Secrets Manager / Systems Manager Parameter Store等の利用を検討する。
* コンテナをroot以外で実行する対応は、アプリのファイルアクセス要件を確認して追加検討する。
* Dockerイメージのタグと.NET/PostgreSQLのバージョンを明示し、意図しないメジャーバージョン更新を避ける。

## 15\. AWS移行を見据えた方針

ローカルDocker Compose構成を、将来的なAWS上のコンテナ実行環境へ移行できるようにする。

初期のAWS検証では、費用を抑えることを優先し、EC2上でDocker Composeを利用する構成を候補とする。AWSリソースは本書のローカルDocker構築とは分離し、AWS側の料金・無料利用枠・リージョン・ネットワーク構成を確認してから作成する。

AWS上ではローカルの `.env` をそのまま配置するのではなく、秘密情報の保管方法、HTTPS、ファイアウォール、DB永続化・バックアップを別途設計する。

## 16\. 構築チェックリスト

### 事前確認

* \[ ] Docker Desktopが起動している。
* \[ ] Docker Engineが利用可能である。
* \[ ] `docker --version` が成功する。
* \[ ] `docker compose version` が成功する。

### ファイル作成

* \[ ] API Dockerfileを作成する。
* \[ ] Web Dockerfileを作成する。
* \[ ] `.dockerignore` を作成する。
* \[ ] `.env.example` を作成する。
* \[ ] ローカル専用 `.env` を作成する。
* \[ ] `docker-compose.yml` を作成する。

### アプリ設定

* \[ ] WebのAPI BaseAddressを環境変数から取得する。
* \[ ] APIのHTTPSリダイレクトと内部HTTP通信を確認する。
* \[ ] DBマイグレーション方式を決定・実装する。
* \[ ] SeederがDB作成後に実行されることを確認する。

### 動作確認

* \[ ] 3コンテナが起動する。
* \[ ] DBがhealthyになる。
* \[ ] APIがDBに接続する。
* \[ ] マイグレーションが成功する。
* \[ ] 初期ロールと初期Adminが登録される。
* \[ ] Web画面が表示される。
* \[ ] ログイン・ログアウトが動作する。
* \[ ] 認証必須APIが動作する。
* \[ ] `docker compose down` 後もDBデータが保持される。
* \[ ] `docker compose down -v` のデータ削除動作を理解している。

## 17\. 2026-12-21時点の確定事項・未完了事項

### 確認済み

* Docker Desktop for Windowsを起動できる。
* Docker Engine（Linux / WSL2）に接続できる。
* Docker CLIおよびDocker Composeが利用可能。
* API / Web / PostgreSQLの3サービス構成を採用する方針。
* Web→APIはDocker内部DNS `api`、API→DBは `db` で接続する方針。
* DBはDocker専用とし、既存の開発DB・テストDBから分離する。
* `.env` で秘密情報を管理しGitへ登録しない。
* API起動時にRole Seeder、Admin Seederが実行される。
* 現在のAPI Program.csにDBマイグレーション処理は存在しない。
* 現在のWeb Program.csのAPI BaseAddressは `https://localhost:7139/` 固定である。
* APIには `app.UseHttpsRedirection()` が設定されている。

### 未実装・要確認

* Dockerfile、Compose、`.dockerignore` の作成。
* Web API BaseAddressの環境変数対応。
* DBマイグレーションの自動適用方式。
* コンテナ間HTTP通信時のHTTPSリダイレクト動作。
* Docker上でのログイン・ログアウト・認証必須APIの検証。
* macOSでのビルド・起動確認。
* AWSへの移行構成と費用確認。

本書の構成は設計方針であり、未実装項目のチェックが完了するまではDocker環境構築完了とはしない。

