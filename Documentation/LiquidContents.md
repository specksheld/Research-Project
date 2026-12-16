# 液体表現の設定

`LiquidContents` は、円筒形の内壁を持つ容器向けの液体メッシュと自由液面を実行時に生成します。`GlasswarePrefabBuilder` で生成するビーカー、試験管、メスシリンダーにはコンポーネントと `QuestGrabbable` を追加済みです。メニューから **Tools > Research Project > Create Glassware Prefabs** を実行してプレハブを更新してください。

## 手動で追加する場合

1. 容器のルートに `Collider` と `QuestGrabbable` を追加します。既存のVRコントローラー処理はこのコンポーネントを使います。
2. 同じルートに `LiquidContents` を追加します。`Inner Radius`、`Bottom Height`、`Rim Height` は容器ルートのローカル座標・メートル単位で、ガラスの内径に合わせます。`Fill Fraction` は容量に対する初期液量です。
3. `Liquid Material` に `ResearchProject/LiquidRefraction` シェーダーを使ったマテリアルを指定します。色・アルファは既存の `LabChemicalBlue` / `LabChemicalAmber` を参考に設定できます。別のシェーダーのマテリアルを指定した場合も、色を引き継いで屈折シェーダー用の実行時マテリアルに変換します。
4. `Index of Refraction` は水なら約 `1.33`、`Spill Particles` は任意です。液量は `SetFillFraction` / `FillFraction` で操作でき、こぼれ量は `OnSpilled` または Inspector の `Spilled` イベントで受け取れます。
5. ネットワーク同期を行う場合は、権威側で更新した `FillFraction` を各クライアントへ送って `SetFillFraction` を呼びます。このプロジェクトにはネットワーク同期パッケージがないため、同期トランスポート自体は追加していません。

## 表現と制約

液面は重力と容器の並進・角加速度から傾きを求め、体積が概ね保たれる位置に配置します。小さなメニスカス、移動に応じた減衰波、液面がリムを越えたときの液量減少・任意の粒子放出を含みます。組み込みレンダーパイプラインの GrabPass で背景を歪め、IOR由来のFresnel反射とハイライトを加えます。

GrabPassは画面背景の近似屈折であり、内部多重反射、色ごとの吸収、正確な容器形状・接触角・流体シミュレーションは行いません。円筒メッシュのため、丸底フラスコや複雑な注ぎ口では内径・液体メッシュを別途調整してください。GrabPassはVRで負荷が高く、透明オブジェクト同士の順序にも制約があります。対象ヘッドセットで描画負荷と片目/両目の見え方を確認し、必要なら液体数・屈折強度を下げてください。
