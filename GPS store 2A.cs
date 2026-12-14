/* ============================================================
 GPS STORE TERMINAL
 Space Engineers Programmable Block Script
 by: Chamberpot 
 for: Star Wars - Stories of the Galaxy server

 Version 1.0 Part 1A+1B+1C+2A, +2B

 Features:
 - Sprite menu system
 - Custom Data GPS database (in Pb's Custom Data)
 - Dynamic menu tree
 - Universal text surface support
 - Draws bought GPS in output LCD, wipes the screen with Timer block. 
 - Physical Space credit transactions

 Block names:
    Containers:
        [Player Wallet]
        [LCD bank]
    LCDs:
        GPS Store Menu
        GPS Store Output
    Timer:
        GPS Store Clear Timer

 Commands:
    Menu:
        Up
        Down
        Select
        Back
    Transaction:
        Buy
    Debug:
        Refresh - Redraw current menu
        Reload - Re-read Custom Data and rebuild menu

 Custom Data setup (GPS library):

    MenuLCD=GPS Store Menu:0
    OutputLCD=GPS Store Output:0

    InputContainer=[Player Wallet]
    BankContainer=[GPS Bank]

    ClearTimer=GPS Store Clear Timer

    [GPS]

    [Folder/Subfolder/Sub-sub-fiolder]
    Item 1|1000|GPS:Trade Station:123:456:789:#FFFFFF:
    Item 2|2500|GPS:Imperial Base:111:222:333:#FFFFFF:

============================================================
*/

const string CREDIT_TYPE =
"MyObjectBuilder_PhysicalObject";

const string CREDIT_SUBTYPE =
"SpaceCredit";

// Runtime State
MenuNode root;
MenuNode currentNode;

int selectedIndex = 0;

IMyTextSurface menuSurface;

Layout layout;

IMyTextSurface outputSurface;

string outputLCDName =
"GPS Store Output";

int outputLCDIndex = 0;

string inputContainerName =
"[Player Wallet]";

string bankContainerName =
"[GPS Bank]";

IMyCargoContainer inputContainer;

IMyCargoContainer bankContainer;

// Failed payment warning variables
bool warningVisible = false;
string warningText = "";

//bool outputActive = false;

// Output clear Timer 
IMyTimerBlock clearTimer;
string clearTimerName =
"GPS Store Clear Timer";

// Classes
class StoreItem
{
    public string Name;
    public int Price;
    public string GPS;
}

class MenuNode
{
    public string Name;

    public MenuNode Parent;

    public List<MenuNode> Children =
        new List<MenuNode>();

    public List<StoreItem> Items =
        new List<StoreItem>();


    public bool HasItems()
    {
        return Items.Count > 0;
    }
}

class Layout
{
    public float Width;
    public float Height;
    public float CenterX;
    public float StartY;
    public float LineHeight;
    public float FontSize;
    public int VisibleRows;
    public float LeftMargin;
    public float VerticalScale;
    public float VisibleHeight;
}

public Program()
{
    Runtime.UpdateFrequency =
        UpdateFrequency.None;

    LoadConfiguration();

    BuildMenu();

    FindScreens();

    FindContainers();

    FindTimer();

    CalculateLayout();

    RenderMenu();
}

public void Main(string argument)
{

    if (argument == null)
        return;

    argument =
        argument.Trim();

    if(argument=="Up")
    MoveSelection(-1);

    else if(argument=="Down")
        MoveSelection(1);

    else if(argument=="Select")
        EnterMenu();

    else if(argument=="Back")
        ExitMenu();

    else if(argument=="Buy")
    {
        BuySelectedItem();
    }

    else if(argument=="Refresh")
        RenderMenu();

    else if(argument=="Reload")
    {
        LoadConfiguration();
        BuildMenu();
        FindScreens();
        FindContainers();
        FindTimer();
        RenderMenu();
    }

    else if(argument=="Debug")
    {
        RenderDebug();
    }

    else if(argument=="Clear")
    {
        ClearOutput();
    }

    else if(argument=="ClearOutput")
    {
        ClearOutput();
    }

}

// Configuration
string menuLCDName =
"GPS Store Menu";

int menuLCDIndex = 0;

void LoadConfiguration()
{

    string data =
        Me.CustomData;


    string[] lines =
        data.Split('\n');


    for(int i=0;i<lines.Length;i++)
    {
        string line =
            lines[i].Trim();

        if(line.StartsWith("MenuLCD="))
        {
            string value =
                line.Substring(8);

            ParseSurfaceTarget(
                value,
                true);
        }

        else if(line.StartsWith("OutputLCD="))
        {
            string value =
                line.Substring(10);

            ParseSurfaceTarget(
                value,
                false);
        }
        else if(line.StartsWith("InputContainer="))
        {
            inputContainerName =
                line.Substring(15).Trim();
        }
        else if(line.StartsWith("BankContainer="))
        {
            bankContainerName =
                line.Substring(14).Trim();
        }
        else if(line.StartsWith("ClearTimer="))
        {
            clearTimerName =
                line.Substring(11).Trim();
        }
    }

}

void ParseSurfaceTarget(string value, bool menu)
{
    string[] split = value.Split(':');

    string blockName = value;

    int index = 0;

    if(split.Length >= 2)
    {
        blockName =
            split[0];

        int.TryParse(
            split[1],
            out index);
    }

    if(menu)
    {
        menuLCDName = blockName;

        menuLCDIndex = index;
    }
    else
    {
        outputLCDName = blockName;

        outputLCDIndex = index;
    }

}

void BuildMenu() // Menu Parser
{

    root =
        new MenuNode();

    root.Name =
        "GPS STORE";


    currentNode=root;


    string[] lines =
        Me.CustomData.Split('\n');


    MenuNode activePath =
        root;


    for(int i=0;i<lines.Length;i++)
    {

        string line =
            lines[i].Trim();


        if(line.Length==0)
            continue;


        if(line.StartsWith("[")
        &&
        line.EndsWith("]"))
        {

            string path =
                line.Substring(
                1,
                line.Length-2);


            if(path=="SETTINGS"
            ||
            path=="GPS")
                continue;


            activePath =
                CreatePath(path);

            continue;
        }



        if(line.Contains("|"))
        {

            string[] parts =
                line.Split('|');


            if(parts.Length>=3)
            {

                StoreItem item =
                    new StoreItem();


                item.Name =
                    parts[0];


                int price=0;

                int.TryParse(
                    parts[1],
                    out price);


                item.Price =
                    price;


                item.GPS =
                    parts[2];


                activePath.Items.Add(item);

            }

        }

    }


    currentNode=root;

    selectedIndex=0;

}

MenuNode CreatePath(string path) // Create Folder Tree
{

    string[] folders =
        path.Split('/');


    MenuNode node =
        root;


    for(int i=0;i<folders.Length;i++)
    {

        MenuNode found=null;


        for(int j=0;j<node.Children.Count;j++)
        {

            if(node.Children[j].Name ==
                folders[i])
            {
                found=node.Children[j];
                break;
            }

        }


        if(found==null)
        {

            found =
                new MenuNode();


            found.Name =
                folders[i];


            found.Parent =
                node;


            node.Children.Add(found);

        }


        node=found;

    }


    return node;

}

void FindScreens() // Screen detection
{

    menuSurface =
        FindSurface(
            menuLCDName,
            menuLCDIndex);

    outputSurface =
        FindSurface(
            outputLCDName,
            outputLCDIndex);

}

IMyTextSurface FindSurface( string blockName, int surfaceIndex) //Screen detection helper
{

    IMyTerminalBlock block =
        GridTerminalSystem.GetBlockWithName(
            blockName);

    if(block == null)
        return null;


    IMyTextSurfaceProvider provider =
        block as IMyTextSurfaceProvider;

    if(provider != null)
    {

        if(surfaceIndex >= 0
        &&
        surfaceIndex <
        provider.SurfaceCount)
        {

            IMyTextSurface surface =
                provider.GetSurface(
                    surfaceIndex);

            surface.ContentType =
                ContentType.SCRIPT;

            surface.Script =
                "";

            return surface;

        }

    }


    IMyTextPanel panel =
        block as IMyTextPanel;

    if(panel != null)
    {

        panel.ContentType =
            ContentType.SCRIPT;

        panel.Script =
            "";

        return panel;

    }

    return null;

}

void FindContainers()
{

    inputContainer =
        GridTerminalSystem.GetBlockWithName(
            inputContainerName)
        as IMyCargoContainer;


    bankContainer =
        GridTerminalSystem.GetBlockWithName(
            bankContainerName)
        as IMyCargoContainer;

}

void CalculateLayout() // Layout Calculation (menu screen)
{

    layout =
        new Layout();


    if(menuSurface==null)
        return;


    Vector2 texture =
        menuSurface.TextureSize;


    Vector2 surface =
        menuSurface.SurfaceSize;


    layout.Width =
        texture.X;


    layout.Height =
        texture.Y;


    layout.CenterX =
        texture.X / 2f;



    // Actual visible height compensation

    layout.VisibleHeight =
        texture.X *
        (surface.Y / surface.X);


    if(layout.VisibleHeight > texture.Y)
        layout.VisibleHeight = texture.Y;



    layout.VerticalScale =
        layout.VisibleHeight /
        texture.Y;



    float screenScale =
        Math.Min(
        texture.X,
        layout.VisibleHeight);



    layout.FontSize =
        screenScale / 500f;

    // NEW: Square and narrow displays
    float aspect =
        texture.X /
        layout.VisibleHeight;


    if(aspect < 1.15f)
    {
        layout.FontSize *= 0.85f;
    }

    if(layout.FontSize < 0.65f)
        layout.FontSize = 0.65f;

    if(layout.FontSize > 1.5f)
        layout.FontSize = 1.5f;

    layout.LineHeight =
        42f * layout.FontSize;

    layout.LeftMargin =
        texture.X * 0.04f;

    layout.StartY =
        texture.Y * 0.26f; // Menu entries starts here vertically.

    float usableHeight =
        texture.Y * 0.56f; // total of screen vertical space from top that can be used for menu.

    layout.VisibleRows =
        (int)(
        usableHeight /
        layout.LineHeight);

    if(layout.VisibleRows < 1)
        layout.VisibleRows = 1;

}
// ------------------------------------------------------------
// Menu Rendering
// ------------------------------------------------------------

// ------------------------------------------------------------
// MENU RENDERER v1C
// Allocation-free sprite renderer
// ------------------------------------------------------------

void RenderMenu()
{
    if(menuSurface==null)
        return;

    CalculateLayout();

    using(MySpriteDrawFrame frame = menuSurface.DrawFrame())
    {
        DrawBackground(frame);

        DrawTitle(frame);

        DrawBreadcrumb(frame);

        DrawDivider(frame);

        DrawMenuEntries(frame);

        DrawWarning(frame);
    }
}

void DrawBackground(MySpriteDrawFrame frame) // Menu Background
{
    MySprite bg =
        new MySprite(
        SpriteType.TEXTURE,
        "SquareSimple",
        new Vector2(
            layout.CenterX,
            layout.Height / 2f),
        new Vector2(
            layout.Width,
            layout.Height),
        Color.Black);

    frame.Add(bg);
}

void DrawTitle(MySpriteDrawFrame frame) // Title at the top
{
    // One control for the whole title
    float titleY = layout.Height * 0.14f;

    // Title font scale
    float titleScale = 1.15f;

    // Calculate bar height from the line height
    float barHeight = layout.LineHeight * titleScale - 14f;

    // Bar is centered behind the text
    MySprite bar = new MySprite(
        SpriteType.TEXTURE,
        "SquareSimple",
        new Vector2(
            layout.Width / 2f,
            titleY + 18f),          // half of the extra height
        new Vector2(
            layout.Width,
            barHeight),
        Color.PaleTurquoise);

    frame.Add(bar);

    // Text
    DrawText(
        frame,
        "YTN DATA BROKER",
        layout.LeftMargin,
        titleY,
        Color.Black,
        titleScale);
}

void DrawBreadcrumb(MySpriteDrawFrame frame) // Breadcrumbs - Menu path
{
    string path =
        GetCurrentPath();

    path =
        TrimBreadcrumb(
            path,
            layout.Width - layout.LeftMargin * 2f);

    DrawText(
        frame,
        path,
        layout.LeftMargin,
        layout.Height * 0.20f,
        Color.DimGray,
        0.9f);
}

void DrawDivider(MySpriteDrawFrame frame) // decorative line
{

    MySprite line =
        new MySprite(
        SpriteType.TEXTURE,
        "SquareSimple",
        new Vector2(
            layout.Width / 2f,
            layout.Height * 0.25f),
        new Vector2(
            layout.Width * 0.93f,
            2f),
        Color.Gray);

    frame.Add(line);

}

void DrawMenuEntries(MySpriteDrawFrame frame) // Main Menu Entries
{
    int index = 0;

    int start = GetScrollStart();

    float y = layout.StartY;

    int drawn = 0;

    // Draw folders

    for(int i=0;
        i<currentNode.Children.Count;
        i++)
    {

        if(index >= start
        &&
        drawn < layout.VisibleRows)
        {

            Color c =
                Color.SkyBlue;


            MenuNode folder =
                currentNode.Children[i];

            int itemCount =
                folder.Children.Count +
                folder.Items.Count;

            string text =
                "[+] "
                +
                folder.Name
                +
                " ("
                +
                itemCount
                +
                ")";

            if(index==selectedIndex)
            {

                c =
                Color.DeepSkyBlue;


                text =
                "> "
                +
                text;

            }

            DrawText(frame,text,layout.LeftMargin,y,c,1.0f);

            y +=
            layout.LineHeight;

            drawn++;

        }

        index++;

    }

    // Draw GPS items
    for(int i=0; i<currentNode.Items.Count; i++)
    {
        if(index >= start
        &&
        drawn < layout.VisibleRows)
        {

            Color c =
                Color.White;

            string name =
                currentNode.Items[i].Name;

            name =
                TrimMenuText(
                    name,
                    38); // Max name lenght before trim.

            string text =
                name;

            if(index==selectedIndex)
            {
                text =
                    text
                    +
                    "  "
                    +
                    currentNode.Items[i].Price
                    +
                    " SC";
            }

            if(index==selectedIndex)
            {
                c =
                Color.DeepSkyBlue;

                text =
                "> "
                +
                text;
            }

            DrawText( frame, text, layout.LeftMargin, y, c, 1.0f);
            y +=
            layout.LineHeight;

            drawn++;
        }

        index++;
    }
}

void DrawWarning(MySpriteDrawFrame frame) // Warning overlay
{

    if(!warningVisible)
        return;


    MySprite box =
        new MySprite(
        SpriteType.TEXTURE,
        "SquareSimple",
        new Vector2(
            layout.CenterX,
            layout.Height * 0.50f),
        new Vector2(
            layout.Width * 0.75f,
            layout.LineHeight * 2.2f),
        new Color(70,0,7,240));

    frame.Add(box);


    DrawText(
        frame,
        warningText,
        layout.CenterX * 0.7f,
        layout.Height * 0.45f,
        Color.White,
        1.2f);

}

int GetScrollStart() // Menu scrolling helper
{

    int total =
        currentNode.Children.Count
        +
        currentNode.Items.Count;

    int start = 0;

    if(selectedIndex >=
       layout.VisibleRows)
    {
        start =
        selectedIndex -
        layout.VisibleRows + 1;
    }


    if(start >
       total - layout.VisibleRows)
    {
        start =
        total - layout.VisibleRows;
    }

    if(start < 0)
        start=0;

    return start;
}

string GetCurrentPath() // Current menu path, helper for breadcrumbs
{
    string result="";

    MenuNode node =
        currentNode;

    while(node != null
    &&
    node.Parent != null)
    {

        if(result=="")
            result=node.Name;

        else
            result=
            node.Name
            +
            "/"
            +
            result;


        node=node.Parent;

    }

    if(result=="")
        result="/";

    return result;
}

string TrimBreadcrumb(string path, float maxWidth)
{
    if(path == null || path == "")
        return "/";

    float charWidth =
        12f * layout.FontSize * 0.9f; // Adjust first number higher if breadcrumbs text overflows the creen or lower if truncates too soon.

    int maxCharacters =
        (int)(maxWidth / charWidth);

    // Keep the complete path if it fits.
    if(path.Length <= maxCharacters)
        return path;

    string[] parts =
        path.Split('/');

    if(parts.Length <= 2)
        return TrimMenuText(path, maxCharacters);

    string first =
        parts[0];

    string last =
        parts[parts.Length - 1];

    string result =
        first + "/.../" + last;

    int firstLength = first.Length;
    int lastLength = last.Length;

    while(result.Length > maxCharacters
        && (firstLength > 1 || lastLength > 1))
    {
        if(firstLength >= lastLength && firstLength > 1)
            firstLength--;
        else if(lastLength > 1)
            lastLength--;

        result =
            first.Substring(0, firstLength)
            + "/.../"
            + last.Substring(0, lastLength);
    }

    return result;
}

string TrimMenuText(string text, int maxCharacters) // Menu item name truncaton helper
{

    if(text == null)
        return "";

    if(text.Length <= maxCharacters)
        return text;

    if(maxCharacters <= 3)
        return "...";

    return text.Substring(0, maxCharacters - 3) + "...";

}

void DrawText( // Sprite Text Helper
    MySpriteDrawFrame frame,
    string text,
    float x,
    float y,
    Color color,
    float size)
{

    MySprite sprite =
        MySprite.CreateText(
            text,
            "Debug",
            color,
            layout.FontSize * size,
            TextAlignment.LEFT);


    sprite.Position =
        new Vector2(
            x,
            y);


    frame.Add(sprite);

}

void DrawText( // Sprite Text Helper Compatibility Overload
    MySpriteDrawFrame frame,
    string text,
    float x,
    float y,
    Color color)
{
    DrawText(
        frame,
        text,
        x,
        y,
        color,
        1.0f);
}

void MoveSelection(int direction) // Navigation
{
    warningVisible = false;

    int count =
        currentNode.Children.Count
        +
        currentNode.Items.Count;


    if(count == 0)
    {
        selectedIndex = 0;
        return;
    }


    selectedIndex += direction;


    if(selectedIndex < 0)
        selectedIndex = count - 1;


    if(selectedIndex >= count)
        selectedIndex = 0;


    RenderMenu();

}

void EnterMenu() // Enter Selected Menu
{
    warningVisible = false;

    int childCount =
        currentNode.Children.Count;

    // Folder selected
    if(selectedIndex < childCount)
    {
        MenuNode next =
            currentNode.Children[selectedIndex];

        currentNode =
            next;

        selectedIndex = 0;

        RenderMenu();

        return;
    }


    // Item selected
    // Purchase system will be added later

    RenderMenu();

}

void ExitMenu() // Go Back
{
    warningVisible = false;

    if(currentNode.Parent != null)
    {

        currentNode =
            currentNode.Parent;


        selectedIndex = 0;


        RenderMenu();

    }

}

bool IsSelectedItem() // Selected Item Helpers
{

    int childCount =
        currentNode.Children.Count;


    if(selectedIndex < childCount)
        return false;


    int itemIndex =
        selectedIndex -
        childCount;


    if(itemIndex >= 0
    &&
    itemIndex < currentNode.Items.Count)
        return true;


    return false;

}

StoreItem GetSelectedItem()
{

    int itemIndex =
        selectedIndex -
        currentNode.Children.Count;


    if(itemIndex >=0
    &&
    itemIndex < currentNode.Items.Count)
    {
        return currentNode.Items[itemIndex];
    }


    return null;

}

void BuySelectedItem()
{
    if(!IsSelectedItem())
        return;

    if(inputContainer == null)
    {
        ShowWarning("NO WALLET");
        return;
    }

    if(bankContainer == null)
    {
        ShowWarning("NO BANK");
        return;
    }

    // Check output LCD BEFORE accepting payment.
    if(outputSurface == null)
    {
        ShowWarning("OUTPUT LCD\nUNAVAILABLE");
        return;
    }

    StoreItem item =
        GetSelectedItem();

    if(item == null)
        return;

    int price = item.Price;

    long availableCredits =
        CountCredits(inputContainer);

    if(availableCredits < price)
    {
        ShowWarning("NOT ENOUGH\n   CREDITS");
        return;
    }

    // Check whether the bank can accept the payment.
    if(!CanBankAcceptCredits(
        inputContainer,
        bankContainer,
        price))
    {
        ShowWarning("BANK FULL");
        return;
    }

    // Record bank balance before transfer.
    long bankBefore =
        CountCredits(bankContainer);

    bool paid =
        TransferCredits(
            inputContainer,
            bankContainer,
            price);

    // Verify the actual amount received by the bank.
    long bankAfter =
        CountCredits(bankContainer);

    long received =
        bankAfter - bankBefore;

    if(!paid || received != price)
    {
        ShowWarning("PAYMENT ERROR\nCONTACT ADMIN");
        return;
    }

    // Deliver GPS only after payment verification.
    if(!DisplayGPS(item.GPS))
    {
        ShowWarning("OUTPUT LCD\nUNAVAILABLE");
        return;
    }

    warningVisible = false;

    StartClearTimer();

    currentNode = root;
    selectedIndex = 0;

    RenderMenu();
}

long CountCredits(
    IMyCargoContainer container)
{
    if(container == null)
        return 0;

    IMyInventory inv =
        container.GetInventory();

    List<MyInventoryItem> items =
        new List<MyInventoryItem>();

    inv.GetItems(items);

    long total = 0;

    for(int i=0;
        i<items.Count;
        i++)
    {
        MyInventoryItem item =
            items[i];

        if(item.Type.TypeId ==
           CREDIT_TYPE
        &&
        item.Type.SubtypeId ==
           CREDIT_SUBTYPE)
        {
            total += (long)item.Amount;
        }
    }

    return total;
}

bool CanBankAcceptCredits(IMyCargoContainer from,IMyCargoContainer to,int amount)
{
    if(from == null || to == null)
        return false;

    IMyInventory fromInv =
        from.GetInventory();

    IMyInventory toInv =
        to.GetInventory();

    List<MyInventoryItem> items =
        new List<MyInventoryItem>();

    fromInv.GetItems(items);

    foreach(MyInventoryItem item in items)
    {
        if(item.Type.TypeId == CREDIT_TYPE &&
           item.Type.SubtypeId == CREDIT_SUBTYPE)
        {
            return toInv.CanItemsBeAdded(
                (VRage.MyFixedPoint)((double)amount),
                item.Type);
        }
    }

    return false;
}

bool TransferCredits(IMyCargoContainer from, IMyCargoContainer to, int amount)
{
    if(from == null || to == null)
        return false;

    IMyInventory fromInv =
        from.GetInventory();

    IMyInventory toInv =
        to.GetInventory();

    List<MyInventoryItem> items =
        new List<MyInventoryItem>();

    fromInv.GetItems(items);

    int remaining =
        amount;

    for(int i=0;
        i<items.Count;
        i++)
    {

        MyInventoryItem item =
            items[i];


        if(item.Type.TypeId ==
           CREDIT_TYPE
        &&
        item.Type.SubtypeId ==
           CREDIT_SUBTYPE)
        {

            int stackAmount =
                (int)item.Amount;


            int transferAmount =
                Math.Min(
                    stackAmount,
                    remaining);


            bool moved =
                fromInv.TransferItemTo(
                    toInv,
                    item,
                    (VRage.MyFixedPoint)
                    ((double)transferAmount));


            if(moved)
            {
                remaining -=
                    transferAmount;
            }


            if(remaining <= 0)
                return true;

        }

    }

    return false;

}

bool DisplayGPS(string gps)
{
    if(outputSurface == null)
        return false;

    outputSurface.ContentType =
        ContentType.TEXT_AND_IMAGE;

    outputSurface.WriteText(
        gps,
        false);

    return true;
}

void ShowWarning(string text)
{

    warningText =
        text;

    warningVisible =
        true;

    RenderMenu();

}

void FindTimer()
{
    clearTimer =
        GridTerminalSystem.GetBlockWithName(
            clearTimerName)
        as IMyTimerBlock;
}

void StartClearTimer()
{

    if(clearTimer == null)
        return;


    clearTimer.TriggerDelay =
        30f;


    clearTimer.StartCountdown();

}

void ClearOutput()
{

    if(outputSurface == null)
        return;


    outputSurface.ContentType =
        ContentType.TEXT_AND_IMAGE;


    outputSurface.WriteText(
        "",
        false);


    //outputActive = false;

}

void RenderDebug()
{
    if(menuSurface==null)
        return;

    using(MySpriteDrawFrame frame =
        menuSurface.DrawFrame())
    {

        DrawBackground(frame);

        float y = 40f;

        DrawText(frame,"GPS STORE DEBUG",
            layout.CenterX,
            y,
            Color.Gold);

        y += 50f;

        DrawText(frame,
            "Resolution: "
            + ((int)layout.Width)
            + " x "
            + ((int)layout.Height),
            layout.CenterX,
            y,
            Color.White);

        y += 40f;

        DrawText(frame,
            "Visible Rows: "
            + layout.VisibleRows,
            layout.CenterX,
            y,
            Color.White);

        y += 40f;

        DrawText(frame,
            "Folders: "
            + currentNode.Children.Count,
            layout.CenterX,
            y,
            Color.White);

        y += 40f;

        DrawText(frame,
            "Items: "
            + currentNode.Items.Count,
            layout.CenterX,
            y,
            Color.White);

        y += 40f;

        DrawText(frame,
            "Selected: "
            + selectedIndex,
            layout.CenterX,
            y,
            Color.White);

        y += 40f;

        DrawText(
            frame,
            "Output LCD: "
            +
            (outputSurface != null),
            layout.LeftMargin,
            y,
            Color.White);

        y += 40f;

        DrawText(
            frame,
            "Input: "
            +
            (inputContainer != null),
            layout.LeftMargin,
            y,
            Color.White);

        y += 40f;

        DrawText(
            frame,
            "Bank: "
            +
            (bankContainer != null),
            layout.LeftMargin,
            y,
            Color.White);

    }

}