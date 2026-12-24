# 06_aws-setup.md

## 1. 文書の目的

本書は、AideaInventoryMngをAWS上に配置し、GitHub ActionsによるCI/CDを利用して、ビルド・テスト・デプロイを自動化するための設計・構築手順を定義する。

本書では、次の内容を対象とする。

- AWS環境の構成
- Dockerコンテナの配置・実行
- データベースの永続化
- ネットワーク・セキュリティ
- GitHub ActionsによるCI（継続的インテグレーション）
- GitHub ActionsによるCD（継続的デリバリー）
- AWSとGitHubの認証連携
- 運用・料金・バックアップ

まだ実装・動作確認していない項目は「未実装」「要確認」と明記する。

## 2. 対象システム

| 項目 | 内容 |
|---|---|
| システム名 | AideaInventoryMng |
| API | ASP.NET Core Web API |
| Web | Blazor Web App（Interactive Server） |
| .NET | .NET 10 |
| ORM | Entity Framework Core 10 |
| DB | PostgreSQL 18 |
| 認証 | ASP.NET Core Identity + JWT Bearer、Web Cookie認証 |
| テスト | xUnit |
| コンテナ | Docker |
| ソース管理 | GitHub |
| CI/CD | GitHub Actions |
| AWSリージョン | 大阪（ap-northeast-3） |

## 3. CI/CDの基本方針

### 3.1 採用サービス

| 用途 | サービス | 役割 |
|---|---|---|
| ソースコード管理 | GitHub | ソースコード・ブランチ管理 |
| CI/CD | GitHub Actions | ビルド・テスト・デプロイ自動化 |
| コンテナ保管 | Amazon ECR | Dockerイメージ保管 |
| コンテナ実行 | Amazon EC2 | Web/API/DB実行 |
| コンテナ管理 | Docker Compose | コンテナ起動・更新 |
| AWS認証 | IAM OIDC | GitHub ActionsとAWSの認証連携 |
| EC2操作 | AWS Systems Manager | EC2へのデプロイ指示 |
| 秘密情報 | AWS Systems Manager Parameter Store | DB接続情報・JWTキー等の保管候補 |

### 3.2 CI/CDの実行方針

| 処理 | 実行条件 | 内容 |
|---|---|---|
| CI | GitHubへのPush | ビルド・テスト・Dockerビルド |
| CI | Pull Request | ビルド・テスト・Dockerビルド |
| CD | masterへのマージ後 | デプロイ処理を開始 |
| CD | 承認前 | AWS本番環境への変更を行わない |
| CD | 承認後 | ECR登録・EC2更新・動作確認 |

CIはPushとPull Requestの両方で実行する。

CDはmasterへのマージ後に実行待ち状態となり、GitHub上で承認された場合のみAWSへデプロイする。

masterへのマージだけでは本番環境を更新しない。

### 3.3 全体構成

```text
開発PC
  |
  | git commit / push
  v
GitHub Repository
  |
  | Push / Pull Request
  v
GitHub Actions（CI）
  |
  +-- ソースコード取得
  |
  +-- NuGet復元
  |
  +-- .NET Build
  |
  +-- xUnit Test
  |
  +-- Docker Build
  |
  +-- CI成功
         |
         | masterへのマージ
         v
GitHub Actions（CD）
  |
  +-- デプロイ対象イメージ作成
  |
  +-- Amazon ECRへ登録
  |
  +-- GitHub Environmentで承認待ち
         |
         | 承認
         v
AWS IAM OIDC認証
  |
  v
AWS Systems Manager
  |
  | Run Command
  v
Amazon EC2
  |
  +-- Docker Compose
  |     |
  |     +-- Web
  |     +-- API
  |     +-- PostgreSQL
  |
  v
デプロイ後の動作確認
```

※上記は採用予定の構成であり、AWS構築・動作確認前の設計図である。

## 4. AWSアーキテクチャ

### 4.1 基本構成

初期構築では費用を抑えることを優先し、EC2上でDocker Composeを実行する方式を第一候補とする。

| AWSリソース | 用途 | 状態 |
|---|---|---|
| EC2 | Web/API/DB実行 | 未構築 |
| EBS | DBデータ永続化 | 未構築 |
| ECR | Dockerイメージ保管 | 未構築 |
| IAM | AWS権限管理 | 未構築 |
| Systems Manager | EC2へのリモート操作 | 未構築 |
| Parameter Store | 秘密情報管理 | 未構築 |
| VPC | ネットワーク | 未構築 |
| Security Group | 通信制御 | 未構築 |

### 4.2 リージョン

AWSリージョンは大阪を採用する。

```text
ap-northeast-3
```

### 4.3 EC2上のコンテナ構成

```text
Internet
   |
   | HTTPS
   v
EC2
   |
   +-- Docker Compose
         |
         +-- web
         |     Blazor Web App
         |
         +-- api
         |     ASP.NET Core Web API
         |
         +-- db
               PostgreSQL 18
               |
               +-- EBS永続化領域
```

初期段階ではDBをEC2上のDockerコンテナとして構築する案を採用候補とする。

RDSを利用する場合との費用・バックアップ・可用性の比較を実施し、最終決定する。

### 4.4 EC2の起動・停止方針

アプリケーションは常時稼働させず、必要なときだけ起動する運用を基本とする。

- 利用開始時にEC2を起動する。
- 利用終了時にEC2を停止する。
- 停止時もEBSのDBデータを保持する。
- 停止中のバックアップ・復旧方法を別途定義する。

EC2停止中もEBS、ECR、固定IP等に料金が発生する場合があるため、総費用を確認する。

## 5. ネットワーク・セキュリティ

### 5.1 通信方針

| 接続元 | 接続先 | 通信 | 方針 |
|---|---|---|---|
| インターネット | Web | HTTPS 443 | 公開対象 |
| Web | API | HTTP 8080 | EC2内部通信 |
| API | DB | PostgreSQL 5432 | EC2内部通信 |
| GitHub Actions | AWS | HTTPS | OIDC認証 |
| GitHub Actions | EC2 | Systems Manager | Run Command |

### 5.2 Security Group

- HTTPSの443番ポートを公開対象とする。
- PostgreSQLの5432番ポートは外部公開しない。
- APIの8080番ポートは外部公開しない。
- SSHの22番ポートは原則として公開しない。
- EC2への操作はSystems Managerを利用する。

### 5.3 HTTPS

本番環境ではHTTPSを必須とする。

TLS証明書の取得・更新方式、ドメインの利用有無、リバースプロキシの採用については別途決定する。

## 6. Docker・アプリケーション配置

### 6.1 Dockerイメージ

以下の2種類のイメージを作成する。

| イメージ | 内容 |
|---|---|
| aidea-api | ASP.NET Core Web API |
| aidea-web | Blazor Web App |

DBは初期構成ではPostgreSQL公式イメージを利用する。

### 6.2 イメージタグ

デプロイ対象の識別にはGitコミットIDを利用する。

例：

```text
aidea-api:<commit-sha>
aidea-web:<commit-sha>
```

同じタグを上書きする運用は避け、コミットごとのイメージを識別できるようにする。

ECRのタグ変更可否・保存期間についても設定を検討する。

### 6.3 EC2上のDocker Compose

EC2には本番用Compose設定を配置する。

本番用Compose設定はローカル開発用Compose設定と分離する。

本番環境の設定値はイメージに含めず、環境変数またはParameter Storeから取得する。

DBの実データはEBS上に永続化する。

## 7. データベース・秘密情報

### 7.1 データベース

| DB | 用途 | AWS環境からの接続 |
|---|---|---|
| aidea_inventory_db | ローカル開発 | 接続禁止 |
| aidea_inventory_test_db | xUnitテスト | 接続禁止 |
| AWS本番DB | 本番環境 | 接続対象 |

AWS本番DBはローカル開発DBやxUnitテストDBと完全に分離する。

### 7.2 マイグレーション

EF Coreのマイグレーションを本番環境へ適用する方法を決定する。

候補：

- デプロイ前に一回限りのMigration処理を実行する。
- 独立したMigrationコンテナを実行する。

複数APIインスタンスから同時にマイグレーションが実行されないようにする。

本番DBのバックアップを取得してからマイグレーションを実施する。

### 7.3 秘密情報

以下の情報はGitHubリポジトリやDockerイメージに含めない。

- DB接続パスワード
- JWT署名キー
- 初期Adminパスワード
- 本番環境の認証情報

Parameter StoreのSecureString等を利用する方式を検討する。

EC2には必要最小限のIAMロールを割り当てる。

## 8. GitHub ActionsによるCI設計

### 8.1 ワークフロー配置

リポジトリのルートに以下を配置する。

```text
.github/
└── workflows/
    ├── ci.yml
    └── deploy.yml
```

### 8.2 CI実行条件

`ci.yml` の実行条件：

- 任意のブランチへのPush
- Pull Requestの作成・更新
- Pull Requestの対象ブランチはmaster

### 8.3 CI処理

| 順序 | 処理 | 内容 |
|---|---|---|
| 1 | Checkout | ソースコード取得 |
| 2 | Setup .NET | .NET 10 SDK設定 |
| 3 | Restore | NuGetパッケージ復元 |
| 4 | Build | ソリューションビルド |
| 5 | PostgreSQL起動 | テスト用DB起動 |
| 6 | Test | xUnit実行 |
| 7 | Docker Build API | APIイメージ作成確認 |
| 8 | Docker Build Web | Webイメージ作成確認 |

### 8.4 ビルドコマンド

```bash
dotnet restore AideaInventoryMng.slnx

dotnet build AideaInventoryMng.slnx \
  -c Release \
  --no-restore

dotnet test AideaInventoryMng.slnx \
  -c Release \
  --no-build
```

### 8.5 テスト用DB

GitHub Actionsの実行環境にPostgreSQLサービスコンテナを起動する。

テスト用DB：

```text
aidea_inventory_test_db
```

CI専用の接続文字列を環境変数で渡す。

現在のテスト環境はUser Secretsを利用しているため、GitHub Actionsでも環境変数からテスト接続文字列を取得できるように調整する。

テストDBには開発DB・Docker DB・本番DBを使用しない。

テスト終了後はCI用DBを破棄する。

### 8.6 CI成功条件

以下をすべて満たした場合にCI成功とする。

- NuGet復元成功
- ソリューションビルド成功
- xUnitテスト全件成功
- API Dockerイメージ作成成功
- Web Dockerイメージ作成成功

テスト失敗時はCDを実行しない。

現在のローカルテスト実績は114件成功である。GitHub Actionsでの成功件数は初回実装後に確認する。

## 9. GitHub ActionsによるCD設計

### 9.1 CD実行条件

`deploy.yml` の実行条件：

- masterブランチへのPush
- masterへのマージ後のコミットを対象とする
- 必要なCIが成功していること

### 9.2 承認方式

GitHub Environmentを利用する。

Environment名：

```text
production
```

Required reviewersを設定し、承認後にデプロイ処理を実行する。

承認前は本番環境の更新を行わない。

承認時には次の情報を確認する。

- デプロイ対象コミットID
- CI実行結果
- xUnitテスト結果
- Dockerイメージ作成結果
- 変更内容

承認後、GitHub ActionsはAWS認証・ECR登録・EC2更新を実施する。

### 9.3 CD処理

| 順序 | 処理 | 内容 |
|---|---|---|
| 1 | Checkout | masterのソース取得 |
| 2 | Environment | production承認待ち |
| 3 | AWS認証 | IAM OIDC |
| 4 | Docker Build | API/Webイメージ作成 |
| 5 | ECR Login | ECR認証 |
| 6 | ECR Push | コミットIDタグで登録 |
| 7 | SSM実行 | EC2へデプロイ指示 |
| 8 | Docker Pull | 新イメージ取得 |
| 9 | Compose更新 | Web/API更新 |
| 10 | Health Check | 起動・応答確認 |

### 9.4 デプロイ後の確認

最低限、以下を確認する。

- EC2が稼働している。
- Dockerコンテナが起動している。
- Web画面へHTTPSでアクセスできる。
- APIがDBへ接続できる。
- ログイン・ログアウトが動作する。
- 認証必須APIが正常に応答する。

失敗時はデプロイログを確認し、前回の正常なイメージへ戻せるようにする。

### 9.5 GitHub ActionsのAWS認証

GitHub ActionsからAWSへアクセスする際はOIDCを利用する。

長期間有効なAWSアクセスキーをGitHub Secretsへ保存する方式は採用しない。

AWS IAMにはGitHub OIDC Providerを登録し、対象リポジトリとEnvironment等を条件として信頼関係を制限する。

GitHub Actions側では必要なジョブに以下の権限を付与する。

```yaml
permissions:
  contents: read
  id-token: write
```

`id-token: write` はOIDCトークンの取得に必要な権限であり、AWSリソースを直接変更する権限ではない。

AWS側のIAMロールにはECRへのイメージ登録、Systems Manager操作等の必要最小限の権限を設定する。

### 9.6 EC2へのデプロイ指示

EC2へのデプロイはAWS Systems Manager Run Commandを利用する。

EC2にはSystems Manager用のIAMロールを割り当て、SSM Agentが管理対象として登録されていることを確認する。

デプロイ時の処理概要：

1. EC2からECRへ認証する。
2. 指定されたコミットIDのAPIイメージを取得する。
3. 指定されたコミットIDのWebイメージを取得する。
4. Docker ComposeでWeb/APIを更新する。
5. コンテナの起動状態を確認する。
6. アプリケーションのHTTP応答を確認する。

EC2へのSSH接続を前提としない。

## 10. GitHub側の設定

### 10.1 Environment

GitHubリポジトリのSettingsからEnvironmentを作成する。

```text
production
```

Required reviewersを設定する。

masterブランチ以外からproduction環境へデプロイできないよう、Deployment branchesの制限を設定する。

### 10.2 GitHub Variables

以下は環境固有の設定値として管理する候補である。

| 変数 | 用途 |
|---|---|
| AWS_REGION | ap-northeast-3 |
| AWS_ROLE_ARN | AWS IAMロールARN |
| ECR_API_REPOSITORY | API用ECRリポジトリ名 |
| ECR_WEB_REPOSITORY | Web用ECRリポジトリ名 |
| EC2_INSTANCE_ID | デプロイ対象EC2 |

実際のアカウントIDやARNはAWS構築後に登録する。

AWS認証用の固定アクセスキーは登録しない。

### 10.3 GitHub Secrets

AWS認証にはOIDCを使うため、長期AWSアクセスキーは不要とする。

本番DBパスワード、JWTキー等はGitHub Actionsへ渡さず、AWS側で管理する。

## 11. ブランチ運用

基本的な開発フロー：

```text
feature/xxx
    |
    | Push
    v
GitHub Actions CI
    |
    | Pull Request
    v
master
    |
    | Merge
    v
GitHub Actions CD
    |
    | 承認
    v
AWS本番環境
```

masterへの直接Pushは原則として避け、Pull Request経由で変更を取り込む。

CIが失敗したPull Requestはmasterへマージしない運用とする。

## 12. ログ・障害対応

### 12.1 GitHub Actions

以下を確認する。

- ワークフロー実行履歴
- ビルドログ
- xUnitテスト結果
- Docker Buildログ
- 承認・拒否履歴
- AWSデプロイ結果

### 12.2 AWS

以下を確認する。

- EC2の状態
- Docker Composeの状態
- API/Webコンテナログ
- PostgreSQLログ
- Systems Managerのコマンド実行結果
- ECRのイメージ一覧

### 12.3 ロールバック

新しいイメージで起動に失敗した場合、前回正常に起動していたイメージタグに戻す。

DBスキーマ変更を伴う場合は、アプリケーションのロールバックだけでは復旧できない可能性があるため、マイグレーションの互換性とDBバックアップを確認する。

## 13. 料金方針

AWSの利用料金を最小限に抑えることを優先する。

| 項目 | 料金上の注意 |
|---|---|
| EC2 | 停止中のコンピューティング料金は通常発生しないが、関連リソースは別途課金 |
| EBS | EC2停止中もストレージ料金が発生 |
| ECR | イメージ保存容量等に応じて課金 |
| Parameter Store | Standardパラメータの範囲・API利用条件を確認 |
| Systems Manager | EC2でのRun Command利用条件を確認 |
| GitHub Actions | GitHubプランの利用枠・超過料金を確認 |

AWSの無料利用枠だけを前提にせず、EC2停止中の料金も含めて見積もる。

ECRの古いイメージを削除するライフサイクルポリシーを設定する。

GitHub Actionsの利用枠も確認し、不要なワークフローの重複実行を避ける。

## 14. バックアップ・復旧

DBデータはEBS上に永続化する。

以下を設計・実装する。

- PostgreSQLの定期バックアップ
- EBSスナップショット
- バックアップの保存期間
- 復旧手順
- 復旧確認
- バックアップデータへのアクセス制御

EC2停止だけではDBのバックアップにならない。

バックアップ先・保存期間・料金はAWS構築前に決定する。

## 15. 構築チェックリスト

### AWS基盤

- [ ] AWSアカウント・大阪リージョン確認
- [ ] VPC・Subnet作成
- [ ] Security Group作成
- [ ] EC2作成
- [ ] EBS設定
- [ ] Docker・Docker Compose導入
- [ ] Systems Manager接続確認
- [ ] ECRリポジトリ作成
- [ ] IAMロール設定
- [ ] OIDC Provider登録
- [ ] Parameter Store設定

### GitHub CI

- [ ] `.github/workflows/ci.yml` 作成
- [ ] PostgreSQLサービスコンテナ設定
- [ ] テスト用接続文字列の環境変数対応
- [ ] .NET Restore成功
- [ ] .NET Build成功
- [ ] xUnit全件成功
- [ ] API Docker Build成功
- [ ] Web Docker Build成功
- [ ] Push時の自動実行確認
- [ ] Pull Request時の自動実行確認

### GitHub CD

- [ ] `.github/workflows/deploy.yml` 作成
- [ ] production Environment作成
- [ ] Required reviewers設定
- [ ] master以外からのデプロイ制限
- [ ] OIDC認証成功
- [ ] ECRへのイメージ登録成功
- [ ] SSM Run Command成功
- [ ] EC2上のDocker Compose更新成功
- [ ] Web/APIの動作確認
- [ ] ロールバック確認

### 運用

- [ ] HTTPS設定
- [ ] DBバックアップ
- [ ] 復旧確認
- [ ] EC2停止・起動確認
- [ ] AWS料金確認
- [ ] GitHub Actions利用枠確認

## 16. 未実装・要確認事項

| 項目 | 状態 |
|---|---|
| AWSアカウント・リージョン設定 | 要確認 |
| AWSネットワーク設計 | 未実装 |
| EC2・EBS構築 | 未実装 |
| ECR構築 | 未実装 |
| IAM OIDC連携 | 未実装 |
| Systems Manager設定 | 未実装 |
| GitHub Actions CI | 未実装 |
| GitHub Actions CD | 未実装 |
| GitHub Environment承認 | 要確認 |
| PostgreSQL本番DB方式 | 要決定 |
| DBバックアップ | 未実装 |
| HTTPS・ドメイン | 要決定 |
| AWS料金見積もり | 未実施 |
| ロールバック | 未実装 |

## 17. 設計上の注意事項

本書の構成はAWS移行とCI/CDの設計案である。

AWSリソースの作成、GitHub Actionsの設定、実際のデプロイが完了するまでは、AWS環境構築完了・CI/CD構築完了とはしない。

また、GitHub EnvironmentのRequired reviewers機能はGitHubのプランおよびリポジトリ公開範囲によって利用条件が異なる。構築前に利用可能か確認する。

本番環境の秘密情報、DBデータ、JWT署名キーをGitHubリポジトリやDockerイメージに含めない。

CI用テストDB、本番DB、ローカル開発DBは完全に分離する。
