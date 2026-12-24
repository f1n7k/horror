# Станция: сборка и импорт

## 1. Сборка .blend и .fbx
Нужен Blender 4.2 LTS (скрипты написаны под его API и ещё ни разу в Blender не запускались).

    cd src
    blender --background --factory-startup --python build_station.py

Без скриншотов (быстрее): добавьте `-- --no-render`.
Результат в `Station/`: `YOHaku_Station_Source.blend`, `YOHaku_Station_Blockout.fbx`, `blender_report.txt`; рендеры в `Screenshots/`.

## 2. Unity (URP)
1. `Unity/Editor/YohakuImporter.cs` → `Assets/YOHaku/Editor/`. Сделайте это ДО копирования моделей.
2. Папку `Station` целиком → `Assets/YOHaku/Station/`. Исходный .blend в проект не копируйте.
3. Меню **YOHaku → Build Station Prefab**: материалы, коллайдеры, свет, LODGroup, static-флаги, prefab.
4. Проверьте оси: пустышка `AxisCheck_EAST` должна быть на X = +25, `SPAWN_Player` на Z = -10. Если знаки обратные, поверните корень на 180° по Y.
5. Игрок: CharacterController, радиус 0.3, высота 1.75, stepOffset 0.3, камера на 1.65. Спавн: `SPAWN_Player` (снаружи, y = -0.9; пол станции y = 0).

## Структура
| Префикс | Что это |
|---|---|
| `Ext_* Air_* Lob_* Cor_* Gen_Op_* Op_Sto_*` | стены, откосы, стёкла |
| `Floor_* Ceiling_* Roof_*` | по комнатам |
| `Door_*` | pivot на петле; вращать вокруг Y; коллайдер дочерний |
| `Interact_*` | рычаги, предохранители, радио, фонари, батареи |
| `COL_*` | коллайдеры (станут BoxCollider) |
| `LIGHT_* SPAWN_*` | маркеры |

Двери экспортируются закрытыми, логики открывания нет. Направление открывания задайте знаком угла и проверьте в сцене.

## Мобильная оптимизация
- Лампы выставлены в Baked: без запекания (Window → Rendering → Lighting → Generate Lighting) сцена будет почти чёрной. Мигающие красные оставьте 2–4 штуки Realtime без теней.
- Lightmap UV генерирует Unity при импорте.
- Геометрии мало (около 26 тыс. треугольников до фасок), узкое место — число объектов (~450). Включите SRP Batcher, static batching, occlusion culling; проверьте Frame Debugger на устройстве.
- Дверные и интерактивные объекты не помечены static.

## Что здесь не сделано
Метель (particle system), туман, звук, логика дверей, анимация маяков, декали. Это blockout с настоящими материалами, а не финальный арт.
