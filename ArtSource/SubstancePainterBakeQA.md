# Blender → Substance 3D Painter → Unity URP: запекание и приёмка

Применять к новым и переделанным ассетам TechnoDeath. Работаем в основном checkout. Не заменяем авторские исходники и не генерируем текстуры внешними Python-шумами. Python управляет Blender/Painter; материалы и экспорт живут в Painter.

## 1. Blender: подготовить пару

- Проверить реальный масштаб, оси, центр и совпадение low/high в наложении. Зафиксировать финальную триангуляцию low **до** запекания; именно этот FBX импортировать в Unity. Проверить направление нормалей, жёсткие грани и UV после экспорта. Нормалка не исправляет гранёный силуэт: контур крупной видимой фаски моделировать.
- Назвать пары сеток по схеме «одинаковое имя + _low / _high». Сверять экспортированные имена в Painter, а не только названия в Blender. При перезагрузке FBX оставить прежнее имя материала low: автосуффикс .001 создаёт другой Texture Set, и старые слои можно потерять из виду.
- UV: без перекрытий, нулевых площадей и случайного зеркалирования. Жёсткая грань требует UV-шва; не всякий UV-шов требует жёсткой грани. На длинной видимой фаске не дробить развёртку на множество мелких островов, если можно оставить непрерывную полосу. Проверять padding с mip-уровнями.

## 2. Painter: проекция и слои

- Указать настоящий high FBX, отключить Low as High, включить Match By Mesh Name. Проверить оболочку в Bake Mode. Подобрать отдельно переднюю и заднюю дистанции: луч должен захватывать high-деталь, не пробивая тонкую деталь насквозь. Не брать миллиметры F61 за универсальный пресет. Если одна дистанция не работает на всех участках, использовать отдельные пары или подогнанную cage, а не повышать дистанцию на всё.
- Для проекта Unity сверить OpenGL и Per Vertex (Compute Tangent Space Per Fragment выключен). При смене tangent basis, UV, нормалей или triangulation запечь заново. В Unity импортировать те же normals и вычислять MikkTSpace, если Painter использовал тот же базис, либо использовать одинаковые экспортированные tangents в обеих программах.
- Выполнить пробный bake, посмотреть Normal, AO, Curvature и ID по отдельности. Под косым светом проверить углы, тонкий кант, места близких деталей, швы и дно. Успешный BakingProcessEnded говорит, что операция закончилась, а не что поверхность чистая. После исправления сделать финальный bake с адекватным AA.
- Красить в родном стеке слоёв Painter. Разделить основу/покрытие/локальный износ по физическому назначению и маскам геометрии, а не заливать всё одинаковой грязью. Сохранить редактируемый .spp вместе с low/high. Записать версию, схему сопоставления, дистанции, AA и набор карт.

## 3. Unity: принять импорт до пуша

- Сверить GUID и материал **на реальном Renderer** в целевой сцене, не только успешный экспорт. URP Metallic: Base Map sRGB, normal type Normal Map (не включать Flip Green для корректного OpenGL), metallic/smoothness линейная и с сохранённой альфой. Проверить мипы, платформенную компрессию и визуал после открытия сохранённой сцены.
- Снять три кадра: обычный вид закрывающий задачу с уровня глаз игрока, крупный план, косой свет на фаску/шов. Сравнить с тем же кадром до изменения. Для диагностики сделать A/B normal on/off и отдельно приглушить smoothness; не принимать отключённую нормалку за исправление. Проверить рядом и в движении; физический VR-прогон отмечать отдельно, если его не было.
- Если дефект пропадает без normal, проверить projection/cage, hard edges/UV, tangent basis и упаковку. Если остаётся с normal off, искать геометрию, пересечение, AO, roughness или мипы. Слишком матовый материал может скрыть дефект, но не убрать его.
- **Не пушить** без визуальной приёмки. Не считать тесты логики приёмкой текстур. В карточке результата указать сцену, контролируемый ракурс, найденные дефекты, статус их исправления и что не проверено. Пуш — отдельное действие по запросу.

## Контрольный случай F61

На общем кадре первая версия выглядела нормально. Крупный кадр в переговорной и тот же кадр с отключённой normal показали полосы именно по запечённой фаске и кромкам опор; гранёный контур в A/B оставался. Рабочее направление: больше геометрии в скруглении, непрерывные UV-полосы, более короткая проекция (с 25 до 8 мм в этом ассете), затем повторить те же три ракурса с включённой normal. QA-утилита проекта: F61TableCloseQA. Она не сохраняет сцену и не меняет материалы на диске.

## Справка

- [Adobe: порядок запекания](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/baking/how-to-bake-mesh-maps)
- [Adobe: настройки mesh maps, cage и совпадение имён](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/baking/mesh-map-settings)
- [Adobe: формат нормалей и tangent space проекта](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/interface/project-configuration)
- [Adobe: API запекания Painter](https://experienceleague.adobe.com/en/docs/substance-3d-dev/painter-python/api/substancepainter-package/baking)
- [Unity: MikkTSpace](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ModelImporterTangents.CalculateMikk.html)


## Painter high-poly file URLs (Windows)

- Pass the high mesh as a real local file URL: `QtCore.QUrl.fromLocalFile(path).toString()` or `Path(path).resolve().as_uri()`. A plain `g:/...` string can become a URL with scheme `g`; the native Painter bake needs `file:///G:/...`.
- Check fresh native Painter log lines for each named high FBX. On F61 the callback reported `BakingStatus.Success` even though the native log showed `Highpoly scene ... could not be loaded` and the exported normals were flat. Do not accept the callback or the presence of a PNG alone.
- Verify that a bevel's exported OpenGL normal carries the expected detail and inspect it after Unity import. On intentionally flat floor samples, verify the finish separately under raking light and inspect the alpha-packed smoothness channel, rather than expecting coarse normal noise.
