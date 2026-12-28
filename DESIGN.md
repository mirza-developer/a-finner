# A-Finner design system: "Firouzeh Glass"

An Android interpretation of Apple's Liquid Glass, for a Persian (RTL) personal finance app.
Code: `A-Finner/DesignSystem/`. If this file and `Tokens.cs` disagree, fix both in the same change.

## 1. Principles
1. **Content first.** Money and account names are the loudest things on screen.
2. **Glass is a layer, not decoration.** It holds controls and grouped data above a calm canvas. Never place glass on glass, except an input inside its own field surface.
3. **One tinted action.** Only the primary action is filled with firouzeh.
4. **Concentric shapes.** Inner radius = outer radius − padding.
5. **Legibility beats translucency.** Text must reach 4.5:1 contrast over the brightest and darkest canvas.

## 2. What is and is not Liquid Glass here
Apple's material refracts and samples the content behind it. MAUI on Android has no built-in backdrop
sampling, so this system approximates it with a translucent vertical fill, a rim-light gradient stroke,
a soft shadow and three color orbs on the canvas. There is no refraction or live blur. Do not claim otherwise.
A real blur (Android 12+ `RenderEffect` in a custom handler) may be added inside `Glass.Surface` only.

## 3. Color
| Token | Light | Dark | Use |
|---|---|---|---|
| Canvas | #EAF2F4 | #07131C | screen background |
| Ink | #0B1E2D | #EFF8FA | primary text |
| InkSoft | #4A6170 | #9FB6C3 | secondary text, placeholders |
| Firouzeh | #0B7F87 | #3FD3D0 | primary action, totals, orb |
| OnFirouzeh | #FFFFFF | #04222A | text on primary |
| Lajvard | #3552D6 | #6F86FF | orb, future charts |
| Saffron | #F2A93B | #F2B95C | orb, warnings (never as text on light) |
| Band | #2E0B7F87 | #3A3FD3D0 | days inside a chosen range (ARGB) |
| Anar | #B9283F | #FF8294 | errors, destructive actions |
| GlassTop / GlassBottom | #CCFFFFFF / #8CFFFFFF | #2EFFFFFF / #14FFFFFF | material fill (ARGB) |
| RimBright / RimFaint | #FFFFFFFF / #330B7F87 | #66FFFFFF / #12FFFFFF | material edge (ARGB) |

To make glass more solid (accessibility), raise the alpha of GlassTop and GlassBottom.

### Dark mode
Dark mode is the same Liquid Glass on a night canvas, not an inverted light theme.

| Property | Light | Dark | Why |
|---|---|---|---|
| Canvas | pale aqua | deep blue-black `#07131C` | glass needs a calm, non-black ground |
| Material fill | 80% to 55% white | 18% to 8% white | thin smoked glass; content stays the brightest thing |
| Rim light | white to firouzeh | 40% to 7% white | the lit top edge defines the shape |
| Shadow opacity | 0.10 | 0.40 | depth is harder to see on dark |
| Orb strength | 0.38 | 0.24 | color through the glass without glare |
| Accents | deep | lifted (see the table above) | keep 4.5:1 contrast |

- Values live in `Tokens.Palette` and `Tokens.Material`. Every color is a `Tone` pair applied with `SetAppTheme`, so screens change at once without reloading.
- The app follows the phone until the person uses «حالت تاریک» in Settings, which then keeps their choice. There is no separate "follow the phone" control.
- `ThemeSwitcher` also sets Android's night mode and system bar icons, so dialogs, pickers and the keyboard match.
- A new color or material value must be defined for both themes.

## 4. Typography: Vazirmatn (OFL, see `docs/licenses`)
| Role | Size | Weight |
|---|---|---|
| Display | 30 | Bold |
| Title | 20 | Medium |
| Body | 16 | Regular |
| Label | 14 | Medium |
| Caption | 12 | Regular |

Never add letter spacing to Persian text. Line height 1.25.

## 5. Space, shape, size
- Spacing: 4, 8, 12, 16, 24, 32 (`Xs S M L Xl Xxl`).
- Radius: card 32, field 16, control 28 (capsule).
- Touch targets 56; content width capped at 520 for tablets, DeX and free-form windows.

## 6. Components (`Glass.*`)
| Component | Factory | Notes |
|---|---|---|
| Glass surface | `Glass.Surface` | cards and grouped content |
| Text | `Glass.Text` | start-aligned, which is right in RTL |
| Button | `Glass.Button` | `Primary`, `Glass`, `Plain`, `Danger` |
| Input | `Glass.Input` + `Glass.Field` | visible label, never placeholder-only |
| Switch row | `Glass.SwitchRow` | settings toggles |
| Navigation bar | `GlassNavBar` | floating glass capsule; `Icons` + label per item; selected item has a tinted pill |
| Screen | `GlassPage` | header, scrolling body, bottom-docked footer, busy and error states |

### Navigation bar
- Items per screen are declared in `Core/Navigation/NavSpec.cs`, wired in `Features/AppNav.cs`, and listed right to left.
- At most five items, each with icon and label. A label may wrap to two lines. Home leads; «خروج» is last where present. Pages reached from another page end with «بازگشت» (arrow pointing right) or, on the account form, lead with it.
- A destructive item (`NavItem.Destructive`) is drawn in Anar and always asks for confirmation.
- Signed-in screens use it; login and onboarding do not.

| Screen | Items |
|---|---|
| Home | خانه، AI، تنظیمات، خروج |
| Manage accounts (opened from Settings) | خانه، تنظیمات، بازگشت (to Settings) |
| Account form | بازگشت (to Manage accounts)، افزودن or ذخیره |
| AI chat | خانه، AI، تنظیمات، خروج |
| Settings | خانه، تنظیمات، خروج |
| Account | خانه، ابتدای فهرست، فیلتر تاریخ |
| Account form | خانه، افزودن |
| Payment selected | دسته‌بندی، برچسب، توضیحات، انصراف |
| Account selected (Home) | ویرایش حساب، تاریخچه، انصراف |
| Account selected (Manage) | حذف، بروزرسانی، انصراف |

### Selection and editing
- Press and hold for 800 ms (`HoldableView`, `HoldRules`) selects a payment or an account; a tap or a scroll does nothing. The device gives a haptic tick and TalkBack announces it.
- A selected card turns solid Firouzeh (`Glass.SetSelected`) and all its text becomes OnFirouzeh. An outline alone is not enough.
- The navigation bar switches to the selection's items. Do not add instruction text to the screen; set a semantic hint for TalkBack.
- List screens are compact: one-line header card, two-line rows (a third for notes), `UseCompactSpacing`.
- One editor panel at a time sits above the bar (`NoteEditor`). Categories and label suggestions are `Glass.Chip`; a selected chip is filled and ticked.
- Back closes the editor, then the selection, then the page.

### AI chat
- The person's bubbles are solid Firouzeh at the start (right); the assistant's are glass at the end (left). Each is inset 32 on the far side and names its speaker to TalkBack.
- The composer (glass input and primary «ارسال») docks above the navigation bar. An empty chat offers three starter questions that fill the input.
- While the service is not ready, the subtitle says the replies are samples.

### Date picker and history filter
- `PersianDatePicker`: inline Shamsi calendar, weeks from Saturday (rightmost). No arrow buttons: swipe right for the next month, left for the previous one, as when turning Persian pages; the new page slides in from the side the finger came from. The same swipe steps a year in the month list and a page in the year list.
- The month and year pills open their lists, which is also the way to move with TalkBack.
- Days are round, 44 across (`Tokens.Size.DayCell`), the one exception to the 56 touch size so seven fit. Range ends are solid Firouzeh joined by a continuous `Band`; today has a Firouzeh ring. Days of other months are blank. The height is fixed at six weeks.
- Swipes use `SwipeArea` with `SwipeRules`; do not use `SwipeGestureRecognizer` over buttons.
- It draws no surface; place it on one. Calendar rules live in `Core/Calendar`.
- «فیلتر تاریخ» opens the panel over the list: quick ranges (۷ روز اخیر، ۳۰ روز اخیر، این ماه، ماه قبل), «از» and «تا» chips, the calendar, a primary button that names the result count, and «حذف فیلتر». Either end may be left open. While a filter is on, a bar above the list shows the range, the count and «حذف فیلتر».

### Header and lists
- Home shows only the app mark (`SetHeaderLogo`, 72). Other screens show a title and subtitle.
- Long lists use `CollectionView` through `SetContent` (never inside a `ScrollView`), load with `Feed<T>`, and use rows without shadows.

### App icon
Turquoise-to-lapis gradient, a glass disc, three rising bars and a saffron sparkle. Sources in `Resources/AppIcon`
(background, foreground, monochrome for Android 13+ themed icons). Keep foreground content within a 139-unit
radius of the center of the 456 canvas (adaptive-icon safe zone). `splash.svg` and `Images/logo.svg` repeat the mark.

## 7. Screen pattern
```csharp
public sealed class ExamplePage : GlassPage
{
    public ExamplePage()
    {
        SetHeader("عنوان", "توضیح کوتاه");
        Body.Add(Glass.Surface(Glass.Text("محتوا")));
        Footer.Add(Glass.Button("ذخیره", () => Run(SaveAsync)));
    }
    private Task SaveAsync() => Task.CompletedTask;
}
```
Put it in `Features/<Name>/`, register it as transient in `MauiProgram`, open it with `Navigator.Go<T>()`.

### Money and history
- Balance cards: label, amount, then actions. The total uses Display in Firouzeh.
- Transaction rows show kind, signed amount, balance and Shamsi date. Money in is Firouzeh, money out is Anar; the word and +/− sign must also say it, never color alone.
- Permission requests: explain in a glass card first, with the button that triggers the system dialog.

## 8. RTL and Persian
- `GlassPage` sets `FlowDirection.RightToLeft`; use `Start`/`End`, never assume left or right.
- Show digits with `PersianText.ToPersianDigits` / `PersianText.Toman`; accept Persian, Arabic and Latin input.
- Money is whole toman in a `long`.

## 9. Motion, states, writing
- Motion only in response to the person's action. No entrance animations.
- Errors say what to fix, appear above the footer and are announced to TalkBack.
- Buttons name their result («ساخت حساب», not «تأیید»). Destructive actions need confirmation.
