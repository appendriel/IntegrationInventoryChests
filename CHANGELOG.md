# Release notes

## 1.2.1
- Fixed: dropping a held item on the Quick Stack button stashed the whole inventory when the UI scale differs from the
  zoom (for example with Zoom Level). The button is now found with UI coordinates.
- Fixed: tools, weapons and other non-stackable items were moved to a chest just because it already had the same one. The
  "same item" rule now applies only to stackable items.

## 1.2.0
- Stash a single item: hold an item on the cursor and click or release it on the Quick Stack button. Only that item is
  stashed, with the usual order (same item first, then category) and animation. The rest of the inventory stays.

## 1.1.0
- Quick Stack now prefers a nearby chest that already holds the same item (any quality) and has room, before a chest that
  only matches by category.
- Inside an open chest, the category of that chest decides.

## 1.0.0
- First release: Convenient Inventory's Quick Stack button follows Convenient Chests' chest categories.
