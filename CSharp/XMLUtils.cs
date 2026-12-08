using System.Xml;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;

namespace CabinetInfirmier.XML;


public static class XMLUtils {    
    public static async Task ValidateXmlFileAsync(string schemaNamespace,
            string xsdFilePath, string xmlFilePath) {
        var settings = new XmlReaderSettings();
        settings.Schemas.Add(schemaNamespace, xsdFilePath);
        settings.ValidationType = ValidationType.Schema;
        Console.WriteLine("Nombre de schemas utilisés dans la validation : " + settings.Schemas.Count);
        settings.ValidationEventHandler += ValidationCallBack;
        using (var readItems = XmlReader.Create(xmlFilePath, settings)) {
            while (readItems.Read()) { }
        }
    }
    private static void ValidationCallBack(object? sender, ValidationEventArgs e) {
        if (e.Severity.Equals(XmlSeverityType.Warning)) {
            Console.Write("WARNING: ");
            Console.WriteLine(e.Message);
        }
        else if (e.Severity.Equals(XmlSeverityType.Error)) {
            Console.Write("ERROR: ");
            Console.WriteLine(e.Message);
        }
    }
    public static void XslTransform(string xmlFilePath, string xsltFilePath, string htmlFilePath, string destinedId)
    {
        XPathDocument xpathDoc = new XPathDocument(xmlFilePath);
        XslCompiledTransform xslt = new XslCompiledTransform();
        // document() est interdit par défaut : on l'autorise (true), sans les scripts (false)
        xslt.Load(xsltFilePath, new XsltSettings(true, false), new XmlUrlResolver());

        // on envoie le numéro de l'infirmière au paramètre destinedId de la feuille
        XsltArgumentList argList = new XsltArgumentList();
        argList.AddParam("destinedId", "", destinedId);

        using (XmlTextWriter htmlWriter = new XmlTextWriter(htmlFilePath, null))
        {
            // le résolveur permet d'aller lire actes.xml pendant la transformation
            xslt.Transform(xpathDoc, argList, htmlWriter, new XmlUrlResolver());
        }
    }
    public static void XslTransform(string xmlFilePath, string xsltFilePath, string htmlFilePath,
        string paramName, string paramValue)
    {
        XPathDocument xpathDoc = new XPathDocument(xmlFilePath);
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(xsltFilePath, new XsltSettings(true, false), new XmlUrlResolver());

        XsltArgumentList argList = new XsltArgumentList();
        argList.AddParam(paramName, "", paramValue);

        using (XmlTextWriter htmlWriter = new XmlTextWriter(htmlFilePath, null))
        {
            xslt.Transform(xpathDoc, argList, htmlWriter, new XmlUrlResolver());
        }
    }
}