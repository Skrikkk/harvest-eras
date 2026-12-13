# 拾穗纪 · Harvest Eras

<!-- 261213 AMD#8 -->

## 摘要

一款以杂交水稻为主线的桌面农场。玩家从山地稻与河边稻的第一袋试验种出发，穿越到古代，为聚落选择早熟或多产的稻种，再安排凉谷与暖岸的春夏农事。**当季多交一批种，下一季还剩多少母本？**

[试玩稳定版 v0.3.1](https://github.com/Skrikkk/harvest-eras/releases/tag/v0.3.1) · [Unity 源码预览 v0.4.0-preview.1](https://github.com/Skrikkk/harvest-eras/releases/tag/v0.4.0-preview.1) · [数值工作台](Unity/README.md) · [桌面版构建](docs/build.md) · [玩法设计](docs/design-case.md)

## 结果

**三系制种**　同样一批母本，山前系能让第一批粮提前两秒成熟，河湾系卖粮后能多留两袋种。两个委托分别奖励早熟与留种。[种批与收益](docs/routes.md)

**两系制种**　春季即可交付四袋。若先繁殖母本，夏末有三种安排能备齐八袋并留下一批母本。再多做一批，库存会涨到十二袋，母本也正好用完。[两季试排结果](docs/rice.csv)

![三种安排的母本和杂交种库存，按交付前计，春季交付路线止于春末](docs/rice.svg)

**Unity 数值工作台**　原版每批制种四袋时，有三种春夏安排能完成丰仓。调到三袋，最高产量仍有九袋，却没有安排能同时满足交付与留种。[参数扫描](Unity/Verification/Sweep.csv)

Unity 工程已通过 C# 规则回归，尚未在 Unity 编辑器内试玩或构建。

## 结论

四袋交付让玩家可以尽早推进主线。丰仓委托给愿意多安排一季的玩家一个留种理由。玩家能否预判两季结果，还需要试玩验证。[复算记录](docs/routes.md#复算)
