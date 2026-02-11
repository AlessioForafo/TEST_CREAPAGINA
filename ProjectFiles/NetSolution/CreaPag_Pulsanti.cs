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

                //MakeEventHandler( // Add the GeneratePdf method to the button
                //myButton, // Object where to create the method
                //FTOptix.UI.ObjectTypes.MouseClickEvent, // Method to be created
                ////InformationModel.GetObject(FTOptix.CoreBase.Objects.CoreCommands),
                //UICommands.OpenDialog,
                //"Set", // Object pointer where to call the method
                //new List<Tuple<string, NodeId, object>> // Method arguments
                //{
                //    // Each row is a tuple, each tuple contains a string (name of the argument), a NodeId (DataType) and an Object (value)
                //    new("Dialog", FTOptix.Core.DataTypes.VariablePointer, NodeId.Empty),
                //    new("Alias", FTOptix.Core.DataTypes.VariablePointer, NodeId.Empty)
                //});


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
        IUAObject callingObject, // The object on which the method is to be called
        string methodName, // The name of the method to be called
        List<Tuple<string, NodeId, object>> arguments = null // List of input arguments (name, data type NodeID, value)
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

        if (arguments != null)
            CreateInputArguments(methodContainer, arguments);

        return eventHandler;
    }

    private void CreateInputArguments(
        IUANode methodContainer,
        List<Tuple<string, NodeId, object>> arguments)
    {
        IUAObject inputArguments = InformationModel.MakeObject("InputArguments");
        methodContainer.Add(inputArguments);

        foreach (var arg in arguments)
        {
            var argumentVariable = inputArguments.Context.NodeFactory.MakeVariable(
                NodeId.Random(inputArguments.NodeId.NamespaceIndex),
                arg.Item1,
                arg.Item2,
                OpcUa.VariableTypes.BaseDataVariableType,
                false,
                arg.Item3);

            inputArguments.Add(argumentVariable);
        }
    }
}
