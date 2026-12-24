## 概要
ASP.NET Core Web APIとPostgreSQLを使用した在庫管理システムです。
商品・倉庫/ロケーション別の在庫を、入庫・出庫・移動・棚卸の各処理を通じて管理します。
開発したアプリケーションはDockerコンテナ化し、AWS(ECS Fargate)上へのデプロイ・検証まで行います。

## 開発目的
C#の既存業務経験をベースに、ASP.NET CoreによるWeb API開発、PostgreSQLを利用したデータベース連携、Dockerによるコンテナ化、およびAWSを使ったクラウド環境の構築・検証を習得する。

## 開発期間
2026年11月(19営業日)

## 開発環境
- OS: Windows 11
- IDE: Visual Studio 2026
- Language: C#
- Framework: ASP.NET Core / .NET 10
- Database: PostgreSQL 18
- ORM: Entity Framework Core 10
- API Documentation: Swagger / OpenAPI
- Test: xUnit
- Container: Docker
- Source Control: Git / GitHub
- CI/CD: GitHub Actions(予定)
- Cloud: AWS(VPC、IAM、ECR、ECS Fargate、ALB、RDS、CloudWatch)

## 開発予定機能
- [x] DBマイグレーション(EF Core)
- [x] 商品マスタ(登録・参照・更新・削除)
- [x] 倉庫・ロケーションマスタ
- [x] 入庫処理
- [x] 出庫処理
- [x] 在庫引当・マイナス在庫防止
- [ ] 排他制御・トランザクション管理
- [ ] 在庫照会(検索・集計)
- [ ] 在庫移動
- [ ] 棚卸
- [ ] 在庫下限アラート
- [ ] 入出庫履歴(検索)
- [ ] CSV出力
- [ ] 管理画面(UI)
- [ ] 入力チェック・例外処理

認証・権限(Cognito等)は対象外です。必要になった場合に追加を検討します。

## 開発スケジュール
| 期間 | 内容 |
|---|---|
| 11/2 〜 11/6 | 調査・設計、共通基盤、商品マスタ |
| 11/9 〜 11/11 | 倉庫・ロケーションマスタ、Docker化、AWS環境構築、初回デプロイ |
| 11/12 〜 11/16 | 入庫・出庫、在庫引当、排他制御 |
| 11/17 〜 11/20 | 在庫照会、在庫移動、棚卸、アラート、入出庫履歴 |
| 11/24 〜 11/25 | CSV出力、管理画面 |
| 11/26 〜 11/30 | テスト・検証、報告書作成、最終デプロイ |

## ディレクトリ構成
```text
AideaInventoryMng
├── AideaInventoryMng.slnx
├── AideaInventoryMng        アプリ本体
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Controllers
│   ├── Data
│   │   └── ApplicationDbContext.cs
│   └── Migrations
├── docs                     設計書・手順書
└── README.md
```

## ドキュメント
設計書・手順書は `docs` フォルダにMarkdownで管理しています。

| ファイル | 内容 | 状況 |
|---|---|---|
| [01_system-overview.md](docs/01_system-overview.md) | システム概要・構成設計書 | 初版 |
| [02_database-design.md](docs/02_database-design.md) | データベース設計書 | 初版 |
| [03_api-design.md](docs/03_api-design.md) | API設計書 | 初版 |
| [04_processing-design.md](docs/04_processing-design.md) | 処理設計書 | 初版 |
| 05_docker-setup.md | Docker環境構築手順書 | 作成予定 |
| 06_aws-setup.md | AWS環境構築手順書 | 作成予定 |
| 07_test-spec-and-result.md | テスト仕様書・結果 | 作成予定 |
| 08_verification-report.md | 動作検証報告書 | 作成予定 |
| 09_issues-and-solutions.md | 問題点・解決方法の一覧 | 作成予定 |
| 10_final-report.md | 最終学習報告書 | 作成予定 |
| 11_screen-design.md | 画面一覧・画面遷移・画面項目設計 | 初版 |



\## 日報

11/2(月)

Entity Framework のマイグレーションについて

https://qiita.com/yutotakakura/items/31ab539321502deacd88


11/4(水)

データベース設計書（02_database-design.md）の作成

Entity Framework Coreの設定

ProductsControllerの作成

Product Entityの作成


11/5(木)
Product のDTO作成完了

Warehouse のEntity、DTO、Controllerの作成

設計書の7.2・7.3修正完了

在庫数量を stocks テーブルで管理する方針を確認


11/6(金)

データベース設計に基づき、Entity Framework Core（EF Core）の初期マイグレーションを再作成し、PostgreSQLへの適用を完了

これにより、在庫管理システムの基盤となる7テーブルをデータベース上に構築できた。

11/9（月）

入庫のためのReceiptsController のPost作成

上記のPostに関係するDTOを３つ作成

上記の内容をSwaggerにて確認テスト実行


11/10(火)

出庫のためのIssuesController のPost作成

上記のPostに関係するDTOを３つ作成

上記の内容をSwaggerにて確認テスト実行



11/11(水)

在庫の引当・引当解除のためのStocksController のPost作成

上記のPostに関係するDTOを2つ作成

上記の内容をSwaggerにて確認テスト実行


11/12(木)
Postgresの排他制御について
https://zenn.dev/tazzae999jp/articles/c48597a1b4348a

「人間が操作する時間」は楽観ロック、「DB更新の瞬間」だけ悲観ロック
https://qiita.com/NagaokaKenichi/items/73040df85b7bd4e9ecfc

在庫の棚卸のためのStocktakesController のPost作成
Postgresでの楽観ロック・悲観ロック・排他制御を確認

上記のPostに関係するDTOを2つ作成

上記の内容をSwaggerにて確認テスト実行


11/13(金) 
在庫の棚卸のためのStocktakesController のGetとPut作成 上記のPutに関係するDTOを2つ作成 Put時の実棚数量の入力チェック、ステータスチェック、棚卸明細の存在確 上記の内容をSwaggerにて確認テスト実行

11/16(月)
在庫の棚卸のためのStocktakesController の更新用のPOST、キャンセル用のPOST作成
要件定義の制限を組み込む（データ存在確認、実施中のみ対応、Locationのロック制御、実棚数量VS引き当て数量の確認、実棚の計算式実行、ステータスを完了に変更もしくは引き戻し）
上記の内容をSwaggerにて確認テスト実行

11/17(火)
画面の要件定義決定（Blazor、ASP.NET Core Web API、C#、EF Core、PostgreSQL ）
画面操作で必要なCommon型作成　(From、 To、 Page、PageSize)
在庫移動履歴のためのControllerの作成
在庫移動履歴のためのDTO２つ作成


11/18(水)
VisualStudio のフロント開発の環境整備
上部ヘッダー、サイドバー、メイン画面（ダッシュボード）の作成
上記の画面のCSS適用


11/19(木)
商品画面の作成、CSS作成
画面側の商品のレスポンス用DTOを作成
商品一覧テーブル、登録ボタン、検索入力欄と検索ボタン作成
APIからデータ取得し覧表示させる

11/20(金)
商品登録用のテーブル作成
CSSをBootstrap方式に改修
画面側の商品のPUT用のレスポンス用DTOを作成
商品画面の登録ボタン押下し、商品登録用のテーブル作成し、APIと連携させ商品登録可能とさせる
登録完了後のモーダルを作成

11/24(火)
商品一覧に編集ボタンを追加-> 編集用モーダル場面へデータ遷移できるよう製造する
商品更新のための編集用のモーダル画面作成
商品更新用のREQUEST, RESPONSEの画面側のDTO作成
更新時のVersion管理を見直しし、各設計書のVersion管理の修正
　＝＞明日はVersion管理されるよう製造すること

11/25(水)
- 商品更新のための編集用のモーダル画面での５項目の入力チェック作成、それに関連するエラーの交通整備
-商品画面にて削除ボタン追加
- 削除確認用のモーダル画面を作成
- 画面側での論理削除削除処理を完成

11/26(木)
- Location画面の作成の前に、backendでのLocationsControllerの見直しし、再定義
- Location DTO Response/Request 3種類作成
- LocationsController内にGET・POST・PUT・DELETEのサービス作成

11/27(金)
- Location 画面の作成
- Locationの一覧の表示させるためのFront側のサービスおよびDTOを作成し、画面表示させる
- Locationの追加ボタン作成し、押下後モーダルで入力し、登録実行させるようにする。
- 入力時の入力チェックを入れて、確認テスト実行済 
以上

11/30(月)
- Location画面に編集ボタン・削除ボタン作成
- 編集用モーダル画面、削除確認用のモーダル画面を作成
- 画面側での論理削除削除処理を完成、
- 実行時のチェックを入れて、Version管理、編集確認、削除確認のテスト実行済 

12/01(火)
- Warehouse画面の新規作成
- 編集部分に編集ボタン・削除ボタン作成
- 編集用モーダル画面、更新用モーダル画面、削除確認用のモーダル画面を作成
- 実行時のチェックを入れて編集確認、削除確認のテスト実行済

12/02(水)
- W在庫変動履歴画面の新規作成
- 変動履歴の検索機能を製造　
- 履歴のデータ表示を20件までとし、ページング機能を製造

12/03(木)
入庫管理画面、出庫管理画面HTMLの作成
入庫登録、出庫登録のためのDTO
入庫指示、出庫指示のフロント側のサービスを作成、入力制御を組み込む

12/04(金)
- 在庫一覧画面
- 在庫一覧のためのDTO4つ作成
- GET ２種類、PUT ２種のサービスを作成、在庫引当、引当解除の挙動を組み込む
- 上記の挙動のテスト完了

12/07(月)
- 在庫管理画面を作成
- 上記画面に棚卸一覧をテーブル表記させる
- 棚卸一覧のためのService 作成、DTO4つ作成
- 一覧テーブルから棚卸新規作成のための画面を作成
- Controllerに新規作成のためのサービスを作成

12/08（火）
- 棚卸一覧画面作成
- 棚卸作業になる棚卸業務実行のための棚卸登録画面作成
- 棚卸業務となる実棚の値を入れ、反映させるようにする
- 棚卸登録の取り消しが実行されること確認
- メイン画面となるダッシュボード画面のためのControllerを作成
- ダッシュボード用のServiceを作成

12/09（水）
- ダッシュボード画面作成完了
- 上記画面に6か月間の棚卸のデータ取扱いの履歴がわかるよう4種類のテーブル・カードを作成し、表示するよう設定
- テストでエラー発生し、原因追及（強制データ削除によるバージョン差異が原因）
- 各部分をテストを進める予定で、xUnitを導入

12/10(木)
- xUnit テスト件数24件
- Stock商品　モデルの単体テスト（初期値、入力制約）
- StockControllerのサービスReserve,Release のテスト（サービスのエラー確認：在庫状態の検出、引当解除数量）
- 上記のテスト実行のためのValidatorを作成し、既存APIに組込む

12/11(金)
- xUnitテスト18件作成
- ReceiptsController, IsssuesController, StocktakesController にある制御部分をテスト対象とするValidatorを３つ作成
- Stocktakes（棚卸）関係の、棚卸数量の制御、入力された数値の制御、バージョンの制御

12/14（月）
- テスト用のPostgresのデータベースを作成
- PostgreSQL接続・マイグレーションテスト
- 上記のDBを利用してCHECK制約、UNIQUE制約のテストチェック
- Stockモデル・予約・解放の単体テスト
以上

12/15（火）
- 在庫⇔棚卸の引き当て数の関係、バージョン違い、のエラーテスト（引当可能数と在庫総数）
- ログイン画面の追加を進める（画面作成、Model作成、接続内容変更JSON）

12/16(水)
- 認証・認可のIdentity,JWTログイン、API認証、管理者/ユーザー権限住み分けを導入
-関連するModelを1件、DTOを２件、AuthController、UsersController を作成
- UsersControllerにて新規ユーザー作成、ユーザー一覧取得、Role更新変更、を作成
- AuthController ではWTトークン生成し、Identity,password照合してLoginできるようする


12/17(木)
- UsersControllerで利用するCreate、UpdateRole、UpdateStatus の３サービスを作成する
- 上記のサービスのテストをMoq（テスト上のみ仮データを作成）を用いてxUnit 16個作成
- Authで各Controller に制限を付けたため、テスト実行方法の交通整理を行う

12/18(金)
- Login Authorization関係を整備、Logoutできるようする
- Login 画面作成し、各ページAdminとUserで制御をかける
- xUnit テストでテスト用DBではなく、本番DBを利用していたことがわかり、テスト接続の修正する
- xUnit にてAuthorization関係をテスト １４件
以上


12/21(月)
- Docker の詳細設計書の作成
- Docker-compose.yml にてPostgreSQL 18、Web API、Blazor Web　の３つのコンテナを作成
- 上記のymlの内容へ設定による現行内容の調整
- yml内容でログイン画面表示を完了
- ログインがなされない認証の問題がありエラー対応中

12/22(火)
- Docker でのログインのエラー解消
　（Cookieに認証データを残すようにする　
　　もといControllerとViewをいっしょにCookieに保存するメソッドを利用する）
- Docker上でのログイン関係のテスト実施
- ユーザー管理画面の実装に着手
　　
12/23(水)
- Docker 環境で静的ファイル、JavaScriptが動作しない問題を解決
- Docker上でのユーザー管理画面の修正し、実装
- Docker 上でのWebプロジェクトの警告５件解消
- Docker上でのxUnit  テスト全体OKに

12/24(木)
- GitHub のGithubActionでCIとCDを設定する
　（JWT設定をActionに対応するよう補正、GitHub Secret にAdminの設定を保存、ActionにてDocker コンテナの作成しDeployさせる）
- CIのときのテストをすべて通るようにC#コードの補正を行う
- AWSでの料金設定を行う
