#region Using directives
using System;
using System.Collections.Generic;
using System.Linq;
using UAManagedCore;
using OpcUa = UAManagedCore.OpcUa;
using FTOptix.UI;
using FTOptix.DataLogger;
using FTOptix.HMIProject;
using FTOptix.WebUI;
using FTOptix.NetLogic;
using FTOptix.NativeUI;
using FTOptix.Store;
using FTOptix.ODBCStore;
using FTOptix.OPCUAServer;
using FTOptix.S7TCP;
using FTOptix.System;
using FTOptix.Retentivity;
using FTOptix.CoreBase;
using FTOptix.CommunicationDriver;
using FTOptix.Core;
using System.IO;
using EventHandler = FTOptix.CoreBase.EventHandler;
using FTOptix.Report;
using System.Windows.Input;
#endregion

public class CreaPag_Pulsanti : BaseNetLogic
{
    [ExportMethod]
    public void Crea()
    {

        var targetPage = Project.Current.Get("UI/Screen1");
        var dialogType = Project.Current.Get<DialogType>("UI/WIDGEWTS/Motor_inverter_Popup");
        var motorNode = Project.Current.Get("Model/MOTOR_INVERTER/FAN-01");


        if (targetPage == null)
        {
            //Log.Error("DesignTimeLogic", $"Pagina non trovata! Verifica il percorso.: {targetPage.BrowseName}");
            Log.Error("DesignTimeLogic", "Pagina non trovata! Verifica il percorso.");

            return;
        }

        // Path to the CSV file
        string filePath = ResourceUri.FromProjectRelativePath("comandi.csv").Uri;
        int InitialTopMargin = 100;
        int InitialLeftMargin = 50;
        int count = 0;
        int topMargin;
        int leftMargin;

        //Crea contenitore
        var myVerticalLayout = InformationModel.Make<ColumnLayout>("ContenitorePulsanti");
        myVerticalLayout.VerticalAlignment = VerticalAlignment.Stretch;
        myVerticalLayout.TopMargin = 80;
        myVerticalLayout.LeftMargin = 30;
        myVerticalLayout.BottomMargin = 80;
        myVerticalLayout.Width = -1;
        myVerticalLayout.HorizontalGap = 20;
        myVerticalLayout.VerticalGap = 20;
        myVerticalLayout.Wrap = true;

        // Read the contents of the CSV file
        using (var reader = new StreamReader(filePath))
        {
            while (!reader.EndOfStream)
            {
                // Read the current line
                var line = reader.ReadLine();

                // Split the line into an array of values
                var values = line.Split(';');



                // Crea il pulsante
                var myButton = InformationModel.MakeObject<Button>("Button_" + values[0]);

                // proprietà del pulsante
                myButton.Text = values[0] + "\r\n" + values[1];
                myButton.Width = 150;
                myButton.Height = 100;
                myButton.WordWrap = true;
                //topMargin = InitialTopMargin + (Convert.ToInt32(myButton.Height) + 20) * count;
                //if (topMargin > 900)
                //{
                //    topMargin = InitialTopMargin;

                //    InitialLeftMargin = InitialLeftMargin + 200;
                //    count = 0;
                //}
                //leftMargin = InitialLeftMargin;
                //myButton.LeftMargin = leftMargin;
                //myButton.TopMargin = topMargin;

                //aggiunta MouseClickEvent
                // Method : OpenDialog
                // Dialog : /Objects/TEST_CREAPAGINA/UI/WIDGEWTS/Motor_inverter_Popup
                // AliasNode : "/Model/MOTOR_INVERTER/FAN-01"
                // AliasNode : "/Model/MOTOR_INVERTER/" + values[0]

                // Optix Commands are located under /Root/Objects/Commands in the Information Model
                var uiCommands = InformationModel.Get(OpcUa.Objects.ObjectsFolder).Get("Commands/UICommands");

                var motorePuntato = Project.Current.Get("Model/MOTOR_INVERTER/" + values[0]);
                if (motorePuntato == null)              
                {
                    Log.Error("Motore " + values[0] + " non trovato!");
                }

                var parentItemArgument = CreateBaseVariableArgument("ParentItem", OpcUa.DataTypes.NodeId, ValueRank.Scalar, NodeId.Empty);
                // Create event handler for the button click to open the dialog with the specified arguments
                _ = MakeEventHandler(
                        myButton, // Object where to create the method
                        FTOptix.UI.ObjectTypes.MouseClickEvent, // Method to be created
                        uiCommands, // Object pointer where to call the method
                        "OpenDialog", // Name of the method to call
                        new List<IUAVariable> // Input arguments
                        {
                            // Each row is a tuple, each tuple contains a string (name of the argument), a NodeId (DataType) and an Object (value)
                            CreateBaseVariableArgument("Dialog", OpcUa.DataTypes.NodeId, ValueRank.Scalar, dialogType.NodeId),
                            // Argument 2 AliasNode (if is multiple need to create an array of NodeId)
                              CreateBaseVariableArgument("AliasNode", OpcUa.DataTypes.NodeId, ValueRank.ScalarOrOneDimension, new NodeId[]{motorePuntato.NodeId}),
                    // Argument 3 ParentItem (is with DynamicLink)
                   parentItemArgument
                        },
                        new List<IUAVariable> // Output arguments
                        {
                    CreateBaseVariableArgument("DialogNodeId", OpcUa.DataTypes.NodeId, ValueRank.Scalar, null)
                        });
                // Create DynamicLink for ParentItem argument to link correctly the button in the dialog hierarchy
                CreateDynamicLinkVariableArgument(myButton, parentItemArgument, DynamicLinkPath.MakeRelativePath(parentItemArgument, myButton));


                // Aggiungi il pulsante alla pagina
                myVerticalLayout.Add(myButton);



                count++;
            }

            targetPage.Add(myVerticalLayout);
            Log.Info("DesignTimeLogic", $"Pulsanti aggiunti a: {targetPage.BrowseName}");

        }


    }

    private FTOptix.CoreBase.EventHandler MakeEventHandler(
        IUANode parentNode, // The parent node to which the event handler is to be added
        NodeId listenEventTypeId, // The NodeID of the event to be listened
        IUANode callingObject, // The object on which the method is to be called
        string methodName, // The name of the method to be called
        List<IUAVariable> inputArguments = null, // List of input arguments (name, data type NodeID, value)
        List<IUAVariable> outputArguments = null // List of output arguments (name, data type NodeID, value)
    )
    {
        // Create event handler object
        var eventHandler = InformationModel.MakeObject<FTOptix.CoreBase.EventHandler>("EventHandler");
        parentNode.Add(eventHandler);

        // Set the ListenEventType variable value to the Node ID of the event to be listened
        eventHandler.ListenEventType = listenEventTypeId;

        // Create method container
        // This must be an unique name if the multiple methods are added to the same button. A random name can also be used
        var methodIndex = eventHandler.MethodsToCall.Any() ? eventHandler.MethodsToCall.Count + 1 : 1;
        var methodContainer = InformationModel.MakeObject($"MethodContainer{methodIndex}");
        eventHandler.MethodsToCall.Add(methodContainer);

        // Create the ObjectPointer variable and set its value to the object on which the method is to be called
        var objectPointerVariable = InformationModel.MakeVariable<NodePointer>("ObjectPointer", OpcUa.DataTypes.NodeId);
        objectPointerVariable.Value = callingObject.NodeId;
        methodContainer.Add(objectPointerVariable);

        // Create the Method variable and set its value to the name of the method to be called
        var methodNameVariable = InformationModel.MakeVariable("Method", OpcUa.DataTypes.String);
        methodNameVariable.Value = methodName;
        methodContainer.Add(methodNameVariable);

        if (inputArguments != null)
            CreateArguments(methodContainer, "InputArguments", inputArguments);

        if (outputArguments != null)
            CreateArguments(methodContainer, "OutputArguments", outputArguments);
        return eventHandler;
    }

    private void CreateArguments(IUANode methodContainer, string objectArgumentBrowseName, List<IUAVariable> arguments)
    {
        IUAObject objectArguments = InformationModel.MakeObject(objectArgumentBrowseName);
        methodContainer.Add(objectArguments);
        foreach (var arg in arguments)
        {
            objectArguments.Add(arg);
        }
    }

    private IUAVariable CreateBaseVariableArgument(string browseName, NodeId dataType, ValueRank rank, object value)
    {
        IUAVariable variableArgument = InformationModel.MakeVariable(browseName, dataType, OpcUa.VariableTypes.BaseDataVariableType);
        variableArgument.ValueRank = rank;
        if (value != null)
            variableArgument.Value = new UAValue(value);
        return variableArgument;
    }

    private void CreateDynamicLinkVariableArgument(IUANode targetNode, IUAVariable argumentVariable, string path)
    {
        var dynamicLink = InformationModel.MakeVariable<DynamicLink>("DynamicLink", FTOptix.Core.DataTypes.NodePath);
        dynamicLink.Value = path;
        argumentVariable.Refs.AddReference(FTOptix.CoreBase.ReferenceTypes.HasDynamicLink, dynamicLink);
    }

    [ExportMethod]
    public void CreaTest()
    {
        var container = Project.Current.Get<RowLayout>("UI/MainWindow/HorizontalLayout1");
        var button = InformationModel.MakeObject<Button>("TestButton");
        button.Text = "Test Button";
        button.VerticalAlignment = VerticalAlignment.Stretch;
        // Optix Commands are located under /Root/Objects/Commands in the Information Model
        var uiCommands = InformationModel.Get(OpcUa.Objects.ObjectsFolder).Get("Commands/UICommands");
        // Get the arguments for test (is DialogBox1 with 3 alias)
        var targetDialog = Project.Current.Get<DialogType>("UI/WIDGEWTS/DialogBox1");
        // Get the objects to be linked as arguments in the method (alias)
        var targetAlias = Project.Current.Get("Model/MOTOR_INVERTER/FAN-01");
        var targetAlias2 = Project.Current.Get("Model/MOTOR_INVERTER/FAN-02");
        var targetAlias3 = Project.Current.Get("Model/MOTOR_INVERTER/FAN-03");
        // For OpenDialog a ParentItem argument is needed to link the button in the dialog hierarchy, 
        // so we create it as base variable argument and then we will link it with DynamicLink for generate a relative path
        var parentItemArgument = CreateBaseVariableArgument("ParentItem", OpcUa.DataTypes.NodeId, ValueRank.Scalar, NodeId.Empty);
        // Create event handler for the button click to open the dialog with the specified arguments
        _ = MakeEventHandler(
                button, // Object where to create the method
                FTOptix.UI.ObjectTypes.MouseClickEvent, // Method to be created
                uiCommands, // Object pointer where to call the method
                "OpenDialog", // Name of the method to call
                new List<IUAVariable> // Input arguments
                {
                   // Each row is a tuple, each tuple contains a string (name of the argument), a NodeId (DataType) and an Object (value)
                   CreateBaseVariableArgument("Dialog", OpcUa.DataTypes.NodeId, ValueRank.Scalar, targetDialog.NodeId),
                   // Argument 2 AliasNode (if is multiple need to create an array of NodeId)
                   CreateBaseVariableArgument("AliasNode", OpcUa.DataTypes.NodeId, ValueRank.ScalarOrOneDimension, new NodeId[]{targetAlias.NodeId, targetAlias2.NodeId, targetAlias3.NodeId}),
                    // Argument 3 ParentItem (is with DynamicLink)
                   parentItemArgument
                },
                new List<IUAVariable> // Output arguments
                {
                    CreateBaseVariableArgument("DialogNodeId", OpcUa.DataTypes.NodeId, ValueRank.Scalar, null)
                });
        // Create DynamicLink for ParentItem argument to link correctly the button in the dialog hierarchy
        CreateDynamicLinkVariableArgument(button, parentItemArgument, DynamicLinkPath.MakeRelativePath(parentItemArgument, button));
        // if the button already exists in the container, it will not be added again
        if (container.Get(button.BrowseName) != null)
        {
            Log.Warning("DesignTimeLogic", $"Il pulsante {button.BrowseName} esiste già nel container.");
            return;
        }
        // Add the button to the container
        container.Add(button);       
    }
}
