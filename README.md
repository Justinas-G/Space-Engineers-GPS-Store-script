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
