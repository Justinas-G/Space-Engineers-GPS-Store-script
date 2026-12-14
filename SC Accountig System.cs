const string CREDIT_TYPE =
"MyObjectBuilder_PhysicalObject";

const string CREDIT_SUBTYPE =
"SpaceCredit";

string inputContainerName =
"[Player Wallet]";

string bankContainerName =
"[Bank]";

IMyCargoContainer inputContainer; // Block name for "cash tray" - for buyer to pace money in

IMyCargoContainer bankContainer; // Block name for "cash register" - for seller to collect money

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

void BuySelectedItem()
{
    if(!IsSelectedItem())
        return;
    
    StoreItem item =
        GetSelectedItem();

    if(item == null)
        return;

    int price = item.Price;

    long availableCredits =
        CountCredits(inputContainer);

    // Check if deposited SC covers price, if not, print warning (must have method for drawing warnings)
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
    // Helpers to track payment glitches:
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

    // Partial transfer warning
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

    StartClearTimer(); // Example of a method trigger, that would start once payment is processed. In this case it's a timer.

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

// Helper to check if containers have space to accept credits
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