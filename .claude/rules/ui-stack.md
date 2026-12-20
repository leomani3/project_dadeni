---
paths:
  - "Assets/Team Square/UI System/**"
  - "Assets/Team Square/Utils/UI/**"
  - "Assets/_GameAssets/Scripts/UI/**"
  - "Assets/_GameAssets/Prefabs/UI/**"
---

### UI stack (4 layers, init cascades downward)
`UIManager` (registers every child `CanvasHandler` **by its concrete Type** in `Awake`, `GetCanvas<T>()`) → `CanvasHandler` (owns a `Canvas`, opens/closes its `UIContainer`s, disables the Canvas only after all containers finish closing; `GetContainer<T>()`) → `UIContainer` (DOTween fade/move in-out, `EnableByDefault`, `OnCloseComplete`) → `AUIElement` (`Init`/`Show`/`Hide`, base of `CustomButton`, currency widgets, …).

Consequences: one `CanvasHandler` subclass per canvas (a second instance of the same type is ignored with a warning), and `AUIElement.Init()` is driven by the container cascade, not only by `Start()`.
