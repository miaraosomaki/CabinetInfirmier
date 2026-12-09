using System.Xml;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;

namespace CabinetInfirmier.XML;


public static class XMLUtils
{
    public static async Task ValidateXmlFileAsync(string schemaNamespace,
        string xsdFilePath, string xmlFilePath)
    {
        var settings = new XmlReaderSettings();
        settings.Schemas.Add(schemaNamespace, xsdFilePath);
        settings.ValidationType = ValidationType.Schema;
        Console.WriteLine("Nombre de schemas utilisés dans la validation : " + settings.Schemas.Count);
        settings.ValidationEventHandler += ValidationCallBack;
        using (var readItems = XmlReader.Create(xmlFilePath, settings))
        {
            while (readItems.Read())
            {
            }
        }
    }

    private static void ValidationCallBack(object? sender, ValidationEventArgs e)
    {
        if (e.Severity.Equals(XmlSeverityType.Warning))
        {
            Console.Write("WARNING: ");
            Console.WriteLine(e.Message);
        }
        else if (e.Severity.Equals(XmlSeverityType.Error))
        {
            Console.Write("ERROR: ");
            Console.WriteLine(e.Message);
        }
    }

    // méthode du prof (7.2) avec le paramètre demandé dans le poly : pour une infirmière on envoie destinedId, pour un patient destinedName
    public static void XslTransform(string xmlFilePath, string xsltFilePath, string htmlFilePath,
        string paramName, string paramValue)
    {
        XPathDocument xpathDoc = new XPathDocument(xmlFilePath);
        XslCompiledTransform xslt = new XslCompiledTransform();
        // true = on autorise document(), sinon les feuilles ne peuvent pas lire actes.xml
        xslt.Load(xsltFilePath, new XsltSettings(true, false), new XmlUrlResolver());

        // le paramètre envoyé à la feuille (ex : destinedId = "002")
        XsltArgumentList argList = new XsltArgumentList();
        argList.AddParam(paramName, "", paramValue);

        // le using ferme le fichier à la fin, sinon la page html pouvait sortir vide
        using (XmlTextWriter htmlWriter = new XmlTextWriter(htmlFilePath, null))
        {
            // il faut aussi le resolver ici, sinon "Resolving of external URIs was prohibited"
            xslt.Transform(xpathDoc, argList, htmlWriter, new XmlUrlResolver());
        }
    }
}