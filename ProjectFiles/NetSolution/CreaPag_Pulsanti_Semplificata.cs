#region Using directives
using System;
using UAManagedCore;
using OpcUa = UAManagedCore.OpcUa;
using FTOptix.UI;
using FTOptix.HMIProject;
using FTOptix.NetLogic;
using FTOptix.S7TCP;
using FTOptix.NativeUI;
using FTOptix.Retentivity;
using FTOptix.CoreBase;
using FTOptix.CommunicationDriver;
using FTOptix.Core;
using System.IO;
#endregion

public class CreaPag_Pulsanti_Semplificata : BaseNetLogic
{
    [ExportMethod]
    public void Crea()
    {

        var targetPage = Project.Current.Get("UI/Screen1");
        var dialogType = Project.Current.Get<DialogType>("UI/WIDGEWTS/Motor_inverter_Popup");
        var motorNode = Project.Current.Get("Model/MOTOR_INVERTER/FAN-01");
        var buttonType = Project.Current.Get("UI/WIDGEWTS/ButtonOpenDialog");


        if (targetPage == null)
        {
            //Log.Error("DesignTimeLogic", $"Pagina non trovata! Verifica il percorso.: {targetPage.BrowseName}");
            Log.Error("DesignTimeLogic", "Pagina non trovata! Verifica il percorso.");

            return;
        }

        // Path to the CSV file
        string filePath = ResourceUri.FromProjectRelativePath("comandi.csv").Uri;                    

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
                var myButtonType = InformationModel.MakeObject("Button_" + values[0], buttonType.NodeId);
                var myButton = (Button)myButtonType;

                // proprietà del pulsante
                myButton.Text = values[0] + "\r\n" + values[1];
                myButton.Width = 150;
                myButton.Height = 100;
                myButton.WordWrap = true;

                var motorePuntato = Project.Current.Get("Model/MOTOR_INVERTER/" + values[0]);
                if (motorePuntato != null)
                {
                    myButton.GetVariable("Motore_Puntato").Value = motorePuntato.NodeId;
                }
                else
                {
                    Log.Error("Motore " +  values[0] + " non trovato!");
                }

                // Aggiungi il pulsante alla pagina
                myVerticalLayout.Add(myButton);         
            }

            targetPage.Add(myVerticalLayout);
            Log.Info("DesignTimeLogic", $"Pulsanti aggiunti a: {targetPage.BrowseName}");
        }
    }
}
